using System.Collections.Concurrent;
using System.Data.Common;
using System.Threading.Channels;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Worker.Beallitasok;
using Iparker.Dwh.Worker.Utemezes;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// Az ütemező (SPEC 9.4/1, FR-01, FR-03, D-12, 0.19) vezérelt idővel: az esedékes időpontban beszúr, a napra már
/// meglévő feladatnál nem, induláskor pótolja az aznap elmúlt időpontot, adatbázis-hibánál újrapróbál, a nap elmúltával
/// kimaradást jelez, és leállításkor kilép.
/// </summary>
public sealed class UtemezoTests
{
    private static readonly TimeSpan _varakozasKorlat = TimeSpan.FromSeconds(10);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FR01_a_napi_kuldes_az_esedekes_idopontban_beszurodik()
    {
        // 2026-12-31 01:00 Budapest (00:00 UTC): a 01:30 még nem jött el, pótolni nincs mit.
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 1, 0));

        var idozito = await k.Ido.KovetkezoIdozitoAsync();
        Assert.Equal(TimeSpan.FromMinutes(30), idozito);
        Assert.Empty(k.Repo.Hivasok);

        k.Ido.Fake.Advance(TimeSpan.FromMinutes(30));

        Assert.Equal(FeladatTipus.NapiKuldes, await k.Repo.KovetkezoHivasAsync());
        await k.Ido.KovetkezoIdozitoAsync();
        Assert.Contains(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.Beszurva && b.Szint == LogLevel.Information);
    }

    [Fact]
    public async Task FR03_az_esti_statuszlekerdezes_20_00_kor_beszurodik()
    {
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 19, 59));
        Assert.Equal(FeladatTipus.NapiKuldes, await k.Repo.KovetkezoHivasAsync()); // a 01:30 pótlása
        await k.Ido.KovetkezoIdozitoAsync();

        k.Ido.Fake.Advance(TimeSpan.FromMinutes(1));

        Assert.Equal(FeladatTipus.StatuszLekerdezes, await k.Repo.KovetkezoHivasAsync());
    }

    [Fact]
    public async Task SPEC941_idempotens_ha_a_napra_mar_van_feladat_nem_hiba_csak_naplo()
    {
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 1, 0), repo: new KamuRepo { MarVolt = true });
        await k.Ido.KovetkezoIdozitoAsync();

        k.Ido.Fake.Advance(TimeSpan.FromMinutes(30));

        Assert.Equal(FeladatTipus.NapiKuldes, await k.Repo.KovetkezoHivasAsync());
        Assert.Equal(TimeSpan.FromHours(1), await k.Ido.KovetkezoIdozitoAsync());
        Assert.Contains(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.MarVolt && b.Szint == LogLevel.Information);
        Assert.DoesNotContain(k.Naplo.Bejegyzesek, b => b.Szint >= LogLevel.Warning);
    }

    [Fact]
    public async Task Utemezes_019_induleskor_az_aznap_elmult_idopont_potlodik_figyelmeztetessel()
    {
        // 03:00-kor indul: a 01:30 elmúlt, a 20:00 még nem.
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 3, 0));

        Assert.Equal(FeladatTipus.NapiKuldes, await k.Repo.KovetkezoHivasAsync());
        await k.Ido.KovetkezoIdozitoAsync();

        Assert.Single(k.Repo.Hivasok);
        var potlas = Assert.Single(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.Potolva);
        Assert.Equal(LogLevel.Warning, potlas.Szint);
    }

    [Fact]
    public async Task Utemezes_019_korabbi_napot_nem_potol_ejfel_utan_indulva_nincs_beszuras()
    {
        // 00:40-kor indul: a tegnapi 01:30 és 20:00 nem pótlódik (BR-10 lefedi), a mai 01:30 még nem jött el.
        await using var k = await Kornyezet.IndulAsync(Bp(2027, 1, 1, 0, 40));

        Assert.Equal(TimeSpan.FromMinutes(50), await k.Ido.KovetkezoIdozitoAsync());
        Assert.Empty(k.Repo.Hivasok);
    }

    [Fact]
    public async Task BR60_adatbazis_hiba_utan_ujraprobal_a_worker_nem_all_le()
    {
        var repo = new KamuRepo { HibakSzama = 1 };
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 1, 0), repo: repo);
        await k.Ido.KovetkezoIdozitoAsync();

        k.Ido.Fake.Advance(TimeSpan.FromMinutes(30));
        Assert.Equal(FeladatTipus.NapiKuldes, await repo.KovetkezoHivasAsync());
        Assert.Equal(Utemezo.UjraprobaIdokoz, await k.Ido.KovetkezoIdozitoAsync());

        k.Ido.Fake.Advance(Utemezo.UjraprobaIdokoz);
        Assert.Equal(FeladatTipus.NapiKuldes, await repo.KovetkezoHivasAsync());
        await k.Ido.KovetkezoIdozitoAsync();

        Assert.Contains(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.BeszurasSikertelen && b.Szint == LogLevel.Warning);
        Assert.Contains(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.Beszurva);
        Assert.False(k.Feladat.IsCompleted);
    }

    [Fact]
    public async Task Utemezes_019_ha_az_uzleti_nap_elmult_a_feladat_kimaradt_riasztassal_es_masnapra_all()
    {
        // 23:59-es napi küldés; az adatbázis a nap végéig hibás.
        var repo = new KamuRepo { HibakSzama = int.MaxValue };
        var beallitas = new UtemezesOptions { NapiKuldes = "59 23 * * *", StatuszLekerdezes = "0 0 30 2 *" };
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 23, 58), repo: repo, beallitas: beallitas);
        await k.Ido.KovetkezoIdozitoAsync();

        k.Ido.Fake.Advance(TimeSpan.FromMinutes(1));
        Assert.Equal(FeladatTipus.NapiKuldes, await repo.KovetkezoHivasAsync());
        await k.Ido.KovetkezoIdozitoAsync();

        // Az újrapróba már január 1-jén esedékes: a december 31-i feladat kimaradt, a következő január 1. 23:59.
        k.Ido.Fake.Advance(Utemezo.UjraprobaIdokoz);
        var idozito = await k.Ido.KovetkezoIdozitoAsync();

        Assert.Single(repo.Hivasok);
        Assert.Equal(Utemezo.MaxVarakozas, idozito);
        var kimaradt = Assert.Single(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.Kimaradt);
        Assert.Equal(LogLevel.Error, kimaradt.Szint);
    }

    [Fact]
    public async Task D12_a_varakozas_legfeljebb_egy_ora_hogy_az_ora_allitasat_kovesse()
    {
        // 02:00-kor a következő időpont a 20:00 (18 óra): óránként újraszámol, beszúrás nélkül.
        var kezdet = Bp(2026, 12, 31, 2, 0);
        await using var k = await Kornyezet.IndulAsync(kezdet);
        Assert.Equal(FeladatTipus.NapiKuldes, await k.Repo.KovetkezoHivasAsync()); // a 01:30 pótlása

        Assert.Equal(Utemezo.MaxVarakozas, await k.Ido.KovetkezoIdozitoAsync());
        k.Ido.Fake.Advance(Utemezo.MaxVarakozas);
        Assert.Equal(Utemezo.MaxVarakozas, await k.Ido.KovetkezoIdozitoAsync());

        Assert.Single(k.Repo.Hivasok);
    }

    [Fact]
    public async Task Nincs_tobb_idopont_eseten_figyelmeztet_es_a_masik_utemezes_mukodik()
    {
        var beallitas = new UtemezesOptions { NapiKuldes = "0 0 30 2 *" };
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 19, 0), beallitas: beallitas);
        await k.Ido.KovetkezoIdozitoAsync();

        k.Ido.Fake.Advance(TimeSpan.FromHours(1));

        Assert.Equal(FeladatTipus.StatuszLekerdezes, await k.Repo.KovetkezoHivasAsync());
        Assert.Contains(k.Naplo.Bejegyzesek, b => b.Esemeny == UtemezoEsemenyek.NincsTobbIdopont && b.Szint == LogLevel.Warning);
    }

    [Fact]
    public async Task Leallitaskor_a_varakozas_megszakad_es_az_utemezo_kilep()
    {
        await using var k = await Kornyezet.IndulAsync(Bp(2026, 12, 31, 1, 0));
        await k.Ido.KovetkezoIdozitoAsync();

        await k.Utemezo.StopAsync(Ct);

        Assert.True(k.Feladat.IsCompleted);
        Assert.False(k.Feladat.IsFaulted);
        Assert.Empty(k.Repo.Hivasok);
    }

    [Fact]
    public void D12_az_utemezo_hosted_servicekent_regisztralt()
    {
        using var host = TesztHost.Epit(
            utemezovel: true,
            szolgaltatasok: s => s.Replace(ServiceDescriptor.Singleton<IKuldesFeladatRepository>(new KamuRepo())));

        Assert.Single(host.Services.GetServices<IHostedService>(), s => s is Utemezo);
    }

    // Budapesti téli idő (+01:00).
    private static DateTimeOffset Bp(int ev, int ho, int nap, int ora, int perc) =>
        new(ev, ho, nap, ora, perc, 0, TimeSpan.FromHours(1));

    private sealed class Kornyezet : IAsyncDisposable
    {
        private readonly LoggerFactory _gyar;

        private Kornyezet(JelzoIdo ido, KamuRepo repo, ListaNaplo naplo, LoggerFactory gyar, Utemezo utemezo)
        {
            _gyar = gyar;
            Ido = ido;
            Repo = repo;
            Naplo = naplo;
            Utemezo = utemezo;
        }

        public JelzoIdo Ido { get; }

        public KamuRepo Repo { get; }

        public ListaNaplo Naplo { get; }

        public Utemezo Utemezo { get; }

        public Task Feladat => Utemezo.ExecuteTask!;

        public static async Task<Kornyezet> IndulAsync(DateTimeOffset most, KamuRepo? repo = null, UtemezesOptions? beallitas = null)
        {
            var ido = new JelzoIdo(new FakeTimeProvider(most));
            var naplo = new ListaNaplo();
            repo ??= new KamuRepo();
            var gyar = new LoggerFactory([naplo]);
            var utemezo = new Utemezo(repo, Options.Create(beallitas ?? new UtemezesOptions()), ido, gyar.CreateLogger<Utemezo>());
            await utemezo.StartAsync(Ct);
            return new Kornyezet(ido, repo, naplo, gyar, utemezo);
        }

        public async ValueTask DisposeAsync()
        {
            await Utemezo.StopAsync(CancellationToken.None);
            Utemezo.Dispose();
            _gyar.Dispose();
        }
    }

    // A FakeTimeProvider köré: jelzi, ha az ütemező időzítőt indít (Task.Delay), így a teszt tudja, mikor várakozik.
    private sealed class JelzoIdo(FakeTimeProvider fake) : TimeProvider
    {
        private readonly Channel<TimeSpan> _idozitok = Channel.CreateUnbounded<TimeSpan>();

        public FakeTimeProvider Fake { get; } = fake;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

        public override long TimestampFrequency => Fake.TimestampFrequency;

        public override DateTimeOffset GetUtcNow() => Fake.GetUtcNow();

        public override long GetTimestamp() => Fake.GetTimestamp();

        public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
        {
            var idozito = Fake.CreateTimer(callback, state, dueTime, period);
            _idozitok.Writer.TryWrite(dueTime);
            return idozito;
        }

        // A következő elindított várakozás hossza.
        public async Task<TimeSpan> KovetkezoIdozitoAsync()
        {
            using var korlat = CancellationTokenSource.CreateLinkedTokenSource(Ct);
            korlat.CancelAfter(_varakozasKorlat);
            return await _idozitok.Reader.ReadAsync(korlat.Token);
        }
    }

    private sealed class KamuRepo : IKuldesFeladatRepository
    {
        private readonly ConcurrentQueue<FeladatTipus> _hivasok = new();
        private readonly Channel<FeladatTipus> _jelzes = Channel.CreateUnbounded<FeladatTipus>();
        private int _id;

        public bool MarVolt { get; init; }

        public int HibakSzama { get; set; }

        public IReadOnlyList<FeladatTipus> Hivasok => [.. _hivasok];

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken)
        {
            _hivasok.Enqueue(tipus);
            _jelzes.Writer.TryWrite(tipus);
            if (HibakSzama > 0)
            {
                HibakSzama--;
                throw new KamuDbException();
            }

            return Task.FromResult(MarVolt ? null : (int?)Interlocked.Increment(ref _id));
        }

        public async Task<FeladatTipus> KovetkezoHivasAsync()
        {
            using var korlat = CancellationTokenSource.CreateLinkedTokenSource(Ct);
            korlat.CancelAfter(_varakozasKorlat);
            return await _jelzes.Reader.ReadAsync(korlat.Token);
        }
    }

    private sealed class KamuDbException : DbException
    {
        public KamuDbException()
            : base("szintetikus adatbázis-hiba")
        {
        }
    }
}

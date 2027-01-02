using System.Collections.Concurrent;
using System.Data.Common;
using System.Threading.Channels;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Worker.Beallitasok;
using Iparker.Dwh.Worker.Feldolgozas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A feladatfeldolgozó háttérszolgáltatás (SPEC 9.4/2, 0.21; FR-20, BR-70) kamu repókkal és <see cref="FakeTimeProvider"/>-rel:
/// a sor várakozás nélkül lemegy, a foglalt zár és az adatbázis-hiba nem állítja le, a naplóesemények stabilak.
/// </summary>
public sealed class FeladatFeldolgozoTests
{
    private static readonly TimeSpan _varakozasKorlat = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _idokoz = TimeSpan.FromSeconds(20);
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SPEC942_a_sor_varakozas_nelkul_lemegy_utana_az_idokozt_varja()
    {
        var repo = new KamuFeladatok();
        repo.Sor.Enqueue(Kapcsolatteszt(1));
        repo.Sor.Enqueue(Kapcsolatteszt(2));
        repo.Sor.Enqueue(Kapcsolatteszt(3));
        await using var k = await Kornyezet.IndulAsync(repo);

        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());

        Assert.Equal([1, 2, 3], repo.Lezarasok.Select(l => l.Id));
        Assert.All(repo.Lezarasok, l => Assert.Equal(FeladatAllapot.Kesz, l.Lezaras.Allapot));
        Assert.Equal(FeladatFeldolgozo.Peldany, repo.KertPeldany);
        Assert.Contains(k.Naplo.Bejegyzesek, b => b is { Szint: LogLevel.Information, Esemeny: FeladatEsemenyek.Indult });
        Assert.Equal(3, k.Naplo.Bejegyzesek.Count(b => b is { Szint: LogLevel.Information, Esemeny: FeladatEsemenyek.Kesz }));
    }

    [Fact]
    public async Task SPEC942_uj_feladatot_a_kovetkezo_korben_vesz_fel()
    {
        var repo = new KamuFeladatok();
        await using var k = await Kornyezet.IndulAsync(repo);
        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());
        Assert.Empty(repo.Lezarasok);

        repo.Sor.Enqueue(Kapcsolatteszt(4));
        k.Ido.Fake.Advance(_idokoz);

        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());
        Assert.Equal(4, Assert.Single(repo.Lezarasok).Id);
    }

    [Fact]
    public async Task FR20_foglalt_zarnal_var_egyszer_figyelmeztet_es_a_felszabadulast_jelzi()
    {
        var repo = new KamuFeladatok();
        repo.Sor.Enqueue(Kapcsolatteszt(1));
        var zar = new KamuZar { Foglalt = true };
        await using var k = await Kornyezet.IndulAsync(repo, zar);

        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());
        k.Ido.Fake.Advance(_idokoz);
        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());
        Assert.Empty(repo.Lezarasok);
        Assert.Single(repo.Sor);

        zar.Foglalt = false;
        k.Ido.Fake.Advance(_idokoz);
        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());

        Assert.Equal(1, Assert.Single(repo.Lezarasok).Id);
        var zarNaplo = k.Naplo.Bejegyzesek.Where(b => b.Esemeny == FeladatEsemenyek.ZarFoglalt).Select(b => b.Szint);
        Assert.Equal([LogLevel.Warning, LogLevel.Debug], zarNaplo);
        Assert.Single(k.Naplo.Bejegyzesek, b => b is { Szint: LogLevel.Information, Esemeny: FeladatEsemenyek.ZarFelszabadult });
    }

    [Fact]
    public async Task BR60_adatbazis_hibanal_figyelmeztet_es_a_kovetkezo_korben_folytatja()
    {
        var repo = new KamuFeladatok { KivetelHibak = 1 };
        repo.Sor.Enqueue(Kapcsolatteszt(1));
        await using var k = await Kornyezet.IndulAsync(repo);

        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());
        Assert.Single(k.Naplo.Bejegyzesek, b => b is { Szint: LogLevel.Warning, Esemeny: FeladatEsemenyek.KorSikertelen });
        Assert.Empty(repo.Lezarasok);

        k.Ido.Fake.Advance(_idokoz);
        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());
        Assert.Equal(1, Assert.Single(repo.Lezarasok).Id);
        Assert.False(k.Feladat.IsCompleted);
    }

    [Fact]
    public async Task SPEC942_a_vegrehajto_kivetele_Error_a_feldolgozo_fut_tovabb()
    {
        var repo = new KamuFeladatok();
        repo.Sor.Enqueue(Kapcsolatteszt(1));
        repo.Sor.Enqueue(Kapcsolatteszt(2));
        var vegrehajto = new KamuVegrehajto((f, _) => f.KuldesFeladatId == 1
            ? throw new InvalidOperationException("váratlan")
            : Task.FromResult(FeladatLezaras.Kesz("ok")));
        await using var k = await Kornyezet.IndulAsync(repo, vegrehajto: vegrehajto);

        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());

        Assert.Equal([FeladatAllapot.Hibas, FeladatAllapot.Kesz], repo.Lezarasok.Select(l => l.Lezaras.Allapot));
        Assert.Single(k.Naplo.Bejegyzesek, b => b is { Szint: LogLevel.Error, Esemeny: FeladatEsemenyek.Kivetel });
        Assert.Single(k.Naplo.Bejegyzesek, b => b is { Szint: LogLevel.Information, Esemeny: FeladatEsemenyek.Kesz });
    }

    [Fact]
    public async Task SPEC942_kimenetenkent_stabil_esemenyazonosito()
    {
        var repo = new KamuFeladatok();

        // Kapcsolattesztnek nem lehet adatköre: érvénytelen (FR-19).
        repo.Sor.Enqueue(new KivettFeladat(1, "Kapcsolatteszt", "Kezi", 3, null, null, default));

        // A DryRunnak nincs végrehajtója.
        repo.Sor.Enqueue(new KivettFeladat(2, "DryRun", "Kezi", 3, """{"Tol":"2026-12-01","Ig":"2026-12-01"}""", null, default));
        repo.Sor.Enqueue(Kapcsolatteszt(3));
        repo.Sor.Enqueue(Kapcsolatteszt(4));
        repo.NemZarhatoLe.Add(4);
        var vegrehajto = new KamuVegrehajto((f, _) => Task.FromResult(f.KuldesFeladatId == 3 ? FeladatLezaras.Hibas("DWH-hiba") : FeladatLezaras.Kesz("ok")));
        await using var k = await Kornyezet.IndulAsync(repo, vegrehajto: vegrehajto);

        Assert.Equal(_idokoz, await k.Ido.KovetkezoIdozitoAsync());

        var naplo = k.Naplo.Bejegyzesek;
        Assert.Single(naplo, b => b is { Szint: LogLevel.Warning, Esemeny: FeladatEsemenyek.Ervenytelen } && b.Uzenet.Contains("AdatkorNemAdhatoMeg", StringComparison.Ordinal));
        Assert.Single(naplo, b => b is { Szint: LogLevel.Warning, Esemeny: FeladatEsemenyek.NincsVegrehajto });
        Assert.Single(naplo, b => b is { Szint: LogLevel.Warning, Esemeny: FeladatEsemenyek.Hibas } && b.Uzenet.Contains("DWH-hiba", StringComparison.Ordinal));
        Assert.Single(naplo, b => b is { Szint: LogLevel.Error, Esemeny: FeladatEsemenyek.NemZarhatoLe });
    }

    [Fact]
    public async Task SPEC942_leallitaskor_a_futo_feladat_Hibas_es_a_feldolgozo_megall()
    {
        var repo = new KamuFeladatok();
        repo.Sor.Enqueue(Kapcsolatteszt(1));
        var elindult = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var vegrehajto = new KamuVegrehajto(async (_, ct) =>
        {
            elindult.SetResult();
            await Task.Delay(Timeout.InfiniteTimeSpan, ct);
            return FeladatLezaras.Kesz("nem jut ide");
        });
        var k = await Kornyezet.IndulAsync(repo, vegrehajto: vegrehajto);
        await elindult.Task.WaitAsync(_varakozasKorlat, Ct);

        await k.DisposeAsync();

        Assert.True(k.Feladat.IsCompleted);
        Assert.Equal(FeladatLezaras.Hibas(FeladatFeldolgozas.LeallitasUzenet), Assert.Single(repo.Lezarasok).Lezaras);
        Assert.Single(k.Naplo.Bejegyzesek, b => b is { Szint: LogLevel.Warning, Esemeny: FeladatEsemenyek.Megszakitva });
    }

    [Fact]
    public void SPEC942_a_feldolgozo_hosted_servicekent_regisztralt_a_teszthost_alapbol_kihagyja()
    {
        using var vele = TesztHost.Epit(feldolgozoval: true);
        using var nelkule = TesztHost.Epit();

        Assert.Single(vele.Services.GetServices<IHostedService>(), s => s is FeladatFeldolgozo);
        Assert.DoesNotContain(nelkule.Services.GetServices<IHostedService>(), s => s is FeladatFeldolgozo);
        Assert.NotNull(vele.Services.GetRequiredService<FeladatFeldolgozas>());
    }

    [Fact]
    public void A_worker_peldany_a_gepnevvel_kezdodik()
    {
        Assert.StartsWith(Environment.MachineName + " ", FeladatFeldolgozo.Peldany, StringComparison.Ordinal);
    }

    private static KivettFeladat Kapcsolatteszt(int id) => new(id, "Kapcsolatteszt", "Kezi", null, null, null, default);

    private sealed class Kornyezet : IAsyncDisposable
    {
        private readonly LoggerFactory _gyar;
        private bool _leallitva;

        private Kornyezet(JelzoIdo ido, ListaNaplo naplo, LoggerFactory gyar, FeladatFeldolgozo feldolgozo)
        {
            _gyar = gyar;
            Ido = ido;
            Naplo = naplo;
            Feldolgozo = feldolgozo;
        }

        public JelzoIdo Ido { get; }

        public ListaNaplo Naplo { get; }

        public FeladatFeldolgozo Feldolgozo { get; }

        public Task Feladat => Feldolgozo.ExecuteTask!;

        public static async Task<Kornyezet> IndulAsync(KamuFeladatok repo, KamuZar? zar = null, KamuVegrehajto? vegrehajto = null)
        {
            var ido = new JelzoIdo(new FakeTimeProvider(_most));
            var naplo = new ListaNaplo();
            var gyar = new LoggerFactory([naplo]);
            var feldolgozas = new FeladatFeldolgozas(
                zar ?? new KamuZar(),
                repo,
                new KamuKuldesek(),
                [vegrehajto ?? new KamuVegrehajto((_, _) => Task.FromResult(FeladatLezaras.Kesz("ok")))],
                ido,
                TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"));
            var feldolgozo = new FeladatFeldolgozo(
                feldolgozas,
                Options.Create(new FeladatOptions { LekerdezesiIdokozMp = (int)_idokoz.TotalSeconds }),
                ido,
                gyar.CreateLogger<FeladatFeldolgozo>());
            await feldolgozo.StartAsync(Ct);
            return new Kornyezet(ido, naplo, gyar, feldolgozo);
        }

        public async ValueTask DisposeAsync()
        {
            if (_leallitva)
            {
                return;
            }

            _leallitva = true;
            await Feldolgozo.StopAsync(CancellationToken.None);
            Feldolgozo.Dispose();
            _gyar.Dispose();
        }
    }

    // A FakeTimeProvider köré: jelzi, ha a feldolgozó időzítőt indít (Task.Delay), így a teszt tudja, mikor várakozik.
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

        public async Task<TimeSpan> KovetkezoIdozitoAsync()
        {
            using var korlat = CancellationTokenSource.CreateLinkedTokenSource(Ct);
            korlat.CancelAfter(_varakozasKorlat);
            return await _idozitok.Reader.ReadAsync(korlat.Token);
        }
    }

    private sealed class KamuZar : IKuldesiZar
    {
        private volatile bool _foglalt;

        public bool Foglalt
        {
            get => _foglalt;
            set => _foglalt = value;
        }

        public Task<IKuldesiZarolas?> MegszerezAsync(TimeSpan varakozas, CancellationToken cancellationToken) =>
            Task.FromResult<IKuldesiZarolas?>(Foglalt ? null : new Zarolas());

        private sealed class Zarolas : IKuldesiZarolas
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class KamuFeladatok : IKuldesFeladatRepository
    {
        public ConcurrentQueue<KivettFeladat> Sor { get; } = new();

        public ConcurrentQueue<(int Id, FeladatLezaras Lezaras)> LezarasSor { get; } = new();

        public IReadOnlyList<(int Id, FeladatLezaras Lezaras)> Lezarasok => [.. LezarasSor];

        public ConcurrentBag<int> NemZarhatoLe { get; } = [];

        public int KivetelHibak { get; set; }

        public string? KertPeldany { get; private set; }

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken)
        {
            KertPeldany = workerPeldany;
            if (KivetelHibak > 0)
            {
                KivetelHibak--;
                throw new KamuDbException();
            }

            return Task.FromResult(Sor.TryDequeue(out var f) ? f : null);
        }

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken)
        {
            LezarasSor.Enqueue((kuldesFeladatId, lezaras));
            return Task.FromResult(!NemZarhatoLe.Contains(kuldesFeladatId));
        }

        public Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuKuldesek : IKuldesLogRepository
    {
        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<FeladatKuldes>>([]);

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class KamuVegrehajto(Func<VegrehajtandoFeladat, CancellationToken, Task<FeladatLezaras>> muvelet) : IFeladatVegrehajto
    {
        public FeladatTipus Tipus => FeladatTipus.Kapcsolatteszt;

        public Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken) =>
            muvelet(feladat, cancellationToken);
    }

    private sealed class KamuDbException : DbException
    {
        public KamuDbException()
            : base("kamu adatbázis-hiba")
        {
        }
    }
}

using System.Collections.Concurrent;
using System.Data.Common;
using System.Net;
using System.Threading.Channels;
using Iparker.Dwh.Core.Szivveres;
using Iparker.Dwh.Worker.Beallitasok;
using Iparker.Dwh.Worker.Szivveres;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A szívverés (SPEC 9.4/4, NFR-31, FR-34, 0.23) vezérelt idővel: induláskor és utána percenként ír, a jelentés mezői,
/// adatbázis-hibánál a worker fut tovább, a health 3 perc után nem egészséges, és a hiba megszűnésekor helyreáll.
/// </summary>
public sealed class SzivveresTests
{
    private static readonly TimeSpan _varakozasKorlat = TimeSpan.FromSeconds(10);

    // 2027-01-01 14:00 UTC = 15:00 Budapest.
    private static readonly DateTimeOffset _indulas = new(2027, 1, 1, 14, 0, 0, TimeSpan.Zero);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task SPEC944_induleskor_azonnal_utana_percenkent_ir()
    {
        await using var k = await Kornyezet.IndulAsync();

        var elso = await k.Repo.KovetkezoAsync();
        Assert.Equal(SzivveresSzabaly.Utem, await k.Ido.KovetkezoIdozitoAsync());
        Assert.Equal(_indulas, elso.Szivveres);

        k.Ido.Fake.Advance(SzivveresSzabaly.Utem);

        var masodik = await k.Repo.KovetkezoAsync();
        Assert.Equal(_indulas + SzivveresSzabaly.Utem, masodik.Szivveres);
        Assert.Equal(_indulas, masodik.Indulas);
    }

    [Fact]
    public async Task FR34_a_jelentes_a_peldanyt_a_kornyezetet_a_verziot_a_kovetkezo_napi_futast_es_a_token_lejaratat_adja()
    {
        await using var k = await Kornyezet.IndulAsync();

        var j = await k.Repo.KovetkezoAsync();

        Assert.Equal(Environment.MachineName, j.Peldany);
        Assert.Equal("TESZT", j.Kornyezet);
        Assert.Equal(WorkerVerzio.Tisztit(j.Verzio), j.Verzio);
        Assert.DoesNotContain('+', j.Verzio);

        // A napi küldés 01:30 Budapest = 00:30 UTC, másnap.
        Assert.Equal(new DateTimeOffset(2027, 1, 2, 0, 30, 0, TimeSpan.Zero), j.KovetkezoNapiFutas);
        Assert.Equal(TesztHost.TokenLejarat, j.TokenLejarat);
    }

    [Fact]
    public async Task NFR31_sikeres_iras_utan_egeszseges()
    {
        // Az első írás a kapunál vár: addig nem egészséges. Kapu nélkül versenyhelyzet lenne, mert az ExecuteAsync a
        // StartAsync után háttérszálon fut, és az első írás a teszt ellenőrzése előtt is lefuthat.
        var repo = new KamuRepo { Kapu = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously) };
        await using var k = await Kornyezet.IndulAsync(repo);
        await k.Repo.KovetkezoAsync();
        Assert.False(k.Figyelo.Egeszseges);

        repo.Kapu.SetResult();
        await k.Ido.KovetkezoIdozitoAsync();

        Assert.True(k.Figyelo.Egeszseges);
        Assert.Equal(_indulas, k.Figyelo.UtolsoSikeres);
        Assert.DoesNotContain(k.Naplo.Bejegyzesek, b => b.Szint >= LogLevel.Warning);
    }

    [Fact]
    public async Task SPEC944_adatbazis_hibanal_fut_tovabb_egyszer_figyelmeztet_es_3_perc_utan_nem_egeszseges()
    {
        var repo = new KamuRepo();
        await using var k = await Kornyezet.IndulAsync(repo);
        await k.Repo.KovetkezoAsync();
        await k.Ido.KovetkezoIdozitoAsync();
        repo.HibakSzama = 4;

        // Négy sikertelen ütem: a worker fut, a figyelmeztetés egyszer; a 3 perces küszöb után nem egészséges.
        for (var i = 1; i <= 4; i++)
        {
            k.Ido.Fake.Advance(SzivveresSzabaly.Utem);
            await k.Repo.KovetkezoAsync();
            await k.Ido.KovetkezoIdozitoAsync();
            Assert.Equal(i <= 3, k.Figyelo.Egeszseges);
        }

        Assert.False(k.Feladat.IsCompleted);
        var figyelmeztetes = Assert.Single(k.Naplo.Bejegyzesek, b => b.Szint >= LogLevel.Warning);
        Assert.Equal((LogLevel.Warning, SzivveresEsemenyek.Sikertelen), (figyelmeztetes.Szint, figyelmeztetes.Esemeny));

        // A hiba megszűnik: újra egészséges, és a helyreállás naplózódik.
        k.Ido.Fake.Advance(SzivveresSzabaly.Utem);
        await k.Repo.KovetkezoAsync();
        await k.Ido.KovetkezoIdozitoAsync();

        Assert.True(k.Figyelo.Egeszseges);
        Assert.Contains(k.Naplo.Bejegyzesek, b => b.Esemeny == SzivveresEsemenyek.Helyreallt && b.Szint == LogLevel.Information);
    }

    [Fact]
    public async Task SPEC944_leallitaskor_kilep()
    {
        var k = await Kornyezet.IndulAsync();
        await k.Repo.KovetkezoAsync();
        await k.Ido.KovetkezoIdozitoAsync();

        await k.DisposeAsync();

        Assert.True(k.Feladat.IsCompleted);
    }

    [Fact]
    public void SPEC944_a_feladat_WorkerPeldany_a_gepnev_es_a_tisztitott_verzio() =>
        Assert.Equal(WorkerAzonosito.Gepnev + " " + WorkerAzonosito.Verzio, Feldolgozas.FeladatFeldolgozo.Peldany);

    private sealed class Kornyezet : IAsyncDisposable
    {
        private readonly LoggerFactory _gyar;

        private Kornyezet(JelzoIdo ido, KamuRepo repo, SzivveresFigyelo figyelo, ListaNaplo naplo, LoggerFactory gyar, SzivveresSzolgaltatas szolgaltatas)
        {
            _gyar = gyar;
            Ido = ido;
            Repo = repo;
            Figyelo = figyelo;
            Naplo = naplo;
            Szolgaltatas = szolgaltatas;
        }

        public JelzoIdo Ido { get; }

        public KamuRepo Repo { get; }

        public SzivveresFigyelo Figyelo { get; }

        public ListaNaplo Naplo { get; }

        public SzivveresSzolgaltatas Szolgaltatas { get; }

        public Task Feladat => Szolgaltatas.ExecuteTask!;

        public static async Task<Kornyezet> IndulAsync(KamuRepo? repo = null)
        {
            var ido = new JelzoIdo(new FakeTimeProvider(_indulas));
            var naplo = new ListaNaplo();
            repo ??= new KamuRepo();
            var figyelo = new SzivveresFigyelo(ido);
            var gyar = new LoggerFactory([naplo]);
            var dwh = new DwhOptions { Kornyezet = "TESZT", Token = TesztJwt.Lejarattal(TesztHost.TokenLejarat) };
            var szolgaltatas = new SzivveresSzolgaltatas(
                repo, figyelo, Options.Create(dwh), Options.Create(new UtemezesOptions()), ido, gyar.CreateLogger<SzivveresSzolgaltatas>());
            await szolgaltatas.StartAsync(Ct);
            return new Kornyezet(ido, repo, figyelo, naplo, gyar, szolgaltatas);
        }

        public async ValueTask DisposeAsync()
        {
            await Szolgaltatas.StopAsync(CancellationToken.None);
            Szolgaltatas.Dispose();
            _gyar.Dispose();
        }
    }

    private sealed class KamuRepo : IWorkerAllapotRepository
    {
        private readonly Channel<WorkerAllapotJelentes> _jelzes = Channel.CreateUnbounded<WorkerAllapotJelentes>();

        public ConcurrentQueue<WorkerAllapotJelentes> Hivasok { get; } = new();

        public int HibakSzama { get; set; }

        // Ha meg van adva, az írás a teszt engedélyéig vár (a jelzés után, az eredmény előtt).
        public TaskCompletionSource? Kapu { get; init; }

        public async Task FrissitAsync(WorkerAllapotJelentes jelentes, CancellationToken cancellationToken)
        {
            Hivasok.Enqueue(jelentes);
            _jelzes.Writer.TryWrite(jelentes);
            if (Kapu is not null)
            {
                await Kapu.Task.WaitAsync(cancellationToken);
            }

            if (HibakSzama > 0)
            {
                HibakSzama--;
                throw new KamuDbException();
            }
        }

        public async Task<WorkerAllapotJelentes> KovetkezoAsync()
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

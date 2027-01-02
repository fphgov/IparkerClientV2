using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Worker.Indulas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// Az indulási ellenőrzések (SPEC 9.4/5): CA-könyvtár (BR-65b), token (FR-43), sémaverzió (D-13), megszakadt küldések
/// (BR-55); a sikertelen ellenőrzés megállítja az indulást, és a naplója kritikus.
/// </summary>
public sealed class IndulasTests
{
    // Elutasított kapcsolat a helyi gépen: gyors, hálózat nélküli adatbázis-hiba.
    private const string ElerhetetlenDb = "Server=tcp:127.0.0.1,1;Database=iparker_teszt;Integrated Security=true;Connect Timeout=2;ConnectRetryCount=0;TrustServerCertificate=true";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void A_lepesek_sorrendje_es_az_ellenorzes_az_elso_hosted_service()
    {
        using var host = TesztHost.Epit(adatbazisLepesekkel: true);

        Assert.Equal(
            [typeof(CaKonyvtarLepes), typeof(TokenLepes), typeof(SemaVerzioLepes), typeof(MegszakadtKuldesLepes)],
            host.Services.GetServices<IIndulasiLepes>().Select(l => l.GetType()));
        Assert.IsType<IndulasiEllenorzes>(host.Services.GetServices<IHostedService>().First());
    }

    [Fact]
    public async Task Az_ellenorzesek_rendben_naplo()
    {
        var naplo = new ListaNaplo();
        using var host = TesztHost.Epit(naplo: naplo);

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);

        Assert.Contains(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.CaKonyvtarBetoltve && b.Szint == LogLevel.Information);
        Assert.Contains(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.TokenErvenyes);
        Assert.Contains(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.EllenorzesKesz);
    }

    [Fact]
    public async Task BR65b_hianyzo_CA_konyvtarral_a_worker_nem_indul()
    {
        var konyvtar = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Tls:CaKonyvtar"] = konyvtar });

        var hiba = await Assert.ThrowsAsync<IndulasiHibaException>(() => host.StartAsync(Ct));

        Assert.Equal("CA-könyvtár", hiba.Ellenorzes);
        Assert.Contains("Dwh:Tls:CaKonyvtar", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR65b_ures_CA_konyvtarral_a_worker_nem_indul()
    {
        var konyvtar = Directory.CreateTempSubdirectory("iparker-dwh-ures-ca-").FullName;
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Tls:CaKonyvtar"] = konyvtar });

        var hiba = await Assert.ThrowsAsync<IndulasiHibaException>(() => host.StartAsync(Ct));

        Assert.Equal("CA-könyvtár", hiba.Ellenorzes);
    }

    [Fact]
    public async Task FR43_lejart_tokennel_a_worker_elindul_es_riasztasi_pontot_ir()
    {
        var naplo = new ListaNaplo();
        using var host = TesztHost.Epit(
            new Dictionary<string, string?> { ["Dwh:Token"] = TesztJwt.Lejarattal(new DateTimeOffset(2020, 1, 1, 0, 0, 0, TimeSpan.Zero)) },
            naplo: naplo);

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);

        var bejegyzes = Assert.Single(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.TokenLejart);
        Assert.Equal(LogLevel.Error, bejegyzes.Szint);
        Assert.Contains("Dwh:Token", bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR43_a_kuszobon_belul_lejaro_tokennel_figyelmeztet()
    {
        var naplo = new ListaNaplo();
        var lejarat = TimeProvider.System.GetUtcNow().AddDays(10).AddHours(1);
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Token"] = TesztJwt.Lejarattal(lejarat) }, naplo: naplo);

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);

        var bejegyzes = Assert.Single(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.TokenHamarosanLejar);
        Assert.Equal(LogLevel.Warning, bejegyzes.Szint);
        Assert.Contains("10 nap", bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task D13_elerhetetlen_adatbazisnal_a_worker_nem_indul_es_a_kapcsolati_karakterlanc_nincs_az_uzenetben()
    {
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["ConnectionStrings:Iparker"] = ElerhetetlenDb }, adatbazisLepesekkel: true);

        var hiba = await Assert.ThrowsAsync<IndulasiHibaException>(() => host.StartAsync(Ct));

        Assert.Equal("Sémaverzió", hiba.Ellenorzes);
        Assert.Contains("ConnectionStrings:Iparker", hiba.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("127.0.0.1", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR55_a_megszakadt_kuldesek_naplozasa_2es_allapotbol_riasztasi_pont()
    {
        var naplo = new ListaNaplo();
        var kuldesek = new KamuKuldesek([Kuldes(10, Csomagelokeszites, 3), Kuldes(11, KuldesInditasa, 6), Kuldes(12, KuldesInditasa, 3)]) { Utkozo = 12 };
        using var host = TesztHost.Epit(naplo: naplo, szolgaltatasok: s => Kamu(s, new KamuZar(foglalt: false), kuldesek, [7]));

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);

        Assert.Equal([10, 11], kuldesek.Valtott);
        var elokeszites = Assert.Single(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.MegszakadtElokeszites);
        Assert.Equal(LogLevel.Warning, elokeszites.Szint);
        Assert.Contains("10", elokeszites.Uzenet, StringComparison.Ordinal);
        var feltoltes = Assert.Single(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.MegszakadtFeltoltes);
        Assert.Equal(LogLevel.Error, feltoltes.Szint);
        Assert.Contains("11", feltoltes.Uzenet, StringComparison.Ordinal);
        Assert.Contains("FR-15", feltoltes.Uzenet, StringComparison.Ordinal);
        Assert.Contains(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.FeladatLezarva && b.Uzenet.Contains('7', StringComparison.Ordinal));
        Assert.Contains(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.MegszakadtUtkozes && b.Uzenet.Contains("12", StringComparison.Ordinal));
    }

    [Fact]
    public async Task BR55_foglalt_zarnal_a_worker_elindul_es_figyelmeztet()
    {
        var naplo = new ListaNaplo();
        var kuldesek = new KamuKuldesek([Kuldes(11, KuldesInditasa, 6)]);
        using var host = TesztHost.Epit(naplo: naplo, szolgaltatasok: s => Kamu(s, new KamuZar(foglalt: true), kuldesek, []));

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);

        Assert.Empty(kuldesek.Valtott);
        Assert.Equal(LogLevel.Warning, Assert.Single(naplo.Bejegyzesek, b => b.Esemeny == IndulasEsemenyek.MegszakadtZarFoglalt).Szint);
    }

    [Fact]
    public async Task BR55_adatbazis_hibanal_a_worker_nem_indul()
    {
        using var host = TesztHost.Epit(szolgaltatasok: s => Kamu(s, new KamuZar(foglalt: false, hiba: true), new KamuKuldesek([]), []));

        var hiba = await Assert.ThrowsAsync<IndulasiHibaException>(() => host.StartAsync(Ct));

        Assert.Equal("Megszakadt küldések", hiba.Ellenorzes);
        Assert.IsType<KuldesiZarHibaException>(hiba.InnerException);
    }

    [Fact]
    public void A_sikertelen_indulasi_ellenorzes_naploja_kritikus_es_megnevezi_az_ellenorzest()
    {
        var naplo = new ListaNaplo();

        WorkerHost.IndulasiHiba(naplo, new IndulasiHibaException("Sémaverzió", "Hiányzó scriptek.", null));

        var (szint, esemeny, uzenet) = Assert.Single(naplo.Bejegyzesek);
        Assert.Equal(LogLevel.Critical, szint);
        Assert.Equal(IndulasEsemenyek.EllenorzesHiba, esemeny);
        Assert.Contains("Sémaverzió", uzenet, StringComparison.Ordinal);
        Assert.Contains("Hiányzó scriptek.", uzenet, StringComparison.Ordinal);
        Assert.NotEqual(WorkerHost.KonfiguracioHibaKilepesiKod, WorkerHost.IndulasiHibaKilepesiKod);
        Assert.NotEqual(0, WorkerHost.IndulasiHibaKilepesiKod);
    }

    private static KuldesLog Kuldes(int id, int statusz, int adatkor) =>
        new(id, new DateOnly(2026, 12, 30), new DateOnly(2026, 12, 30), 0, null, null, false, statusz, null, Guid.Empty.ToString("D"), null, null, adatkor, null);

    // A megszakadt-felismerés lépése marad, de kamu zárral és repókkal (a tesztben nincs adatbázis).
    private static void Kamu(IServiceCollection s, KamuZar zar, KamuKuldesek kuldesek, IReadOnlyList<int> futoFeladatok)
    {
        s.Replace(ServiceDescriptor.Singleton<IKuldesiZar>(zar));
        s.Replace(ServiceDescriptor.Singleton<IKuldesLogRepository>(kuldesek));
        s.Replace(ServiceDescriptor.Singleton<IKuldesFeladatRepository>(new KamuFeladatok(futoFeladatok)));
        s.AddSingleton<IIndulasiLepes, MegszakadtKuldesLepes>();
    }

    private sealed class KamuZar(bool foglalt, bool hiba = false) : IKuldesiZar
    {
        public Task<IKuldesiZarolas?> MegszerezAsync(TimeSpan varakozas, CancellationToken cancellationToken) =>
            hiba
                ? throw new KuldesiZarHibaException(-999)
                : Task.FromResult<IKuldesiZarolas?>(foglalt ? null : new Zarolas());

        private sealed class Zarolas : IKuldesiZarolas
        {
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class KamuFeladatok(IReadOnlyList<int> futok) : IKuldesFeladatRepository
    {
        public Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken) => Task.FromResult(futok);

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuKuldesek(IReadOnlyList<KuldesLog> folyamatban) : IKuldesLogRepository
    {
        public int? Utkozo { get; init; }

        public List<int> Valtott { get; } = [];

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => Task.FromResult(folyamatban);

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
        {
            if (valtas.KuldesLogId == Utkozo)
            {
                throw new AllapotUtkozesException(valtas.KuldesLogId, valtas.RegiStatusz!.Value);
            }

            Valtott.Add(valtas.KuldesLogId);
            return Task.CompletedTask;
        }

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

using System.Text.Json;
using Iparker.Dwh.Worker.Beallitasok;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A konfiguráció ellenőrzése induláskor (SPEC 10, <c>ValidateOnStart</c>): hibás vagy hiányzó beállítással a worker nem
/// indul, az üzenet megnevezi a kulcsot, és titkot nem tartalmaz (NFR-10, NFR-30).
/// </summary>
public sealed class KonfiguracioTests
{
    // Szintetikus, nem titok: azt ellenőrzik, hogy a token és a jelszó értéke nem kerül a hibaüzenetbe (NFR-10).
    private const string SzintetikusJelszo = "nemvalodijelszo";
    private const string SzintetikusKapcsolat = "Server=sql.pelda.test;Password=" + SzintetikusJelszo;

    private static readonly string _szintetikusTitok = TesztJwt.Lejarattal(TesztHost.TokenLejarat);

    public static TheoryData<string, string?, string> HibasBeallitasok => new()
    {
        { "ConnectionStrings:Iparker", null, nameof(AdatbazisOptions.Iparker) },
        { "Dwh:Kornyezet", "FEJLESZTES", nameof(DwhOptions.Kornyezet) },
        { "Dwh:Kornyezet", null, nameof(DwhOptions.Kornyezet) },
        { "Dwh:Endpoint", "http://gw.pelda.test/DWHFileService", "Dwh:Endpoint" },
        { "Dwh:Endpoint", "nem-cim", "Dwh:Endpoint" },
        { "Dwh:Token", null, nameof(DwhOptions.Token) },
        { "Dwh:Token", "nem-jwt", "Dwh:Token" },
        { "Dwh:Endpoint", "https://gw.kkszb.gov.hu/interop/DWH/v1", "NFR-05" },
        { "Dwh:Endpoint", "https://localhost:9443/DWHFileService", "NFR-05" },
        { "Dwh:TenantId", "nem-guid", "Dwh:TenantId" },
        { "Dwh:Pir", "73a638", nameof(DwhOptions.Pir) },
        { "Dwh:Feltoltes:MaxProbalkozas", "0", nameof(DwhFeltoltesOptions.MaxProbalkozas) },
        { "Dwh:FeltoltesIdokorlatMp", "0", nameof(DwhOptions.FeltoltesIdokorlatMp) },
        { "Dwh:Tls:CaKonyvtar", null, nameof(DwhTlsOptions.CaKonyvtar) },
        { "Deperson:BaseUrl", "ftp://deperson.pelda.test", "Deperson" },
        { "Deperson:BaseUrl", null, nameof(DepersonOptions.BaseUrl) },
        { "Deperson:IdokorlatMp", "0", "Deperson" },
        { "Utemezes:Idozona", "Europe/Atlantisz", "Utemezes:Idozona" },
        { "Utemezes:NapiKuldes", "61 1 * * *", "Utemezes:NapiKuldes" },
        { "Utemezes:NapiKuldes", "0 30 1 * * *", "Utemezes:NapiKuldes" },
        { "Utemezes:StatuszLekerdezes", "este nyolckor", "Utemezes:StatuszLekerdezes" },
        { "Feladat:LekerdezesiIdokozMp", "0", nameof(FeladatOptions.LekerdezesiIdokozMp) },
        { "Csomagtar:MegorzesNap", "0", nameof(CsomagtarOptions.MegorzesNap) },
        { "Ertesites:Smtp:Host", null, nameof(ErtesitesSmtpOptions.Host) },
        { "Ertesites:Smtp:Felado", "nem-cim", "Ertesites" },
        { "Ertesites:Smtp:Port", "70000", "Ertesites" },
        { "Ertesites:Cimzettek:Uzemelteto", "uzem@pelda.test; rossz", "Ertesites" },
        { "Ertesites:TokenFigyelmeztetesNap", "30,-1", "Ertesites" },
        { "Ertesites:TokenFigyelmeztetesNap", string.Empty, "Ertesites" },
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [MemberData(nameof(HibasBeallitasok))]
    public async Task Hibas_beallitassal_a_worker_nem_indul_es_megnevezi_a_kulcsot(string kulcs, string? ertek, string elvartKulcs)
    {
        using var host = TesztHost.Epit(new Dictionary<string, string?>
        {
            [kulcs] = ertek,
            ["Dwh:Token"] = kulcs == "Dwh:Token" ? ertek : _szintetikusTitok,
            ["ConnectionStrings:Iparker"] = kulcs == "ConnectionStrings:Iparker" ? ertek : SzintetikusKapcsolat,
        });

        var hiba = await Assert.ThrowsAnyAsync<OptionsValidationException>(() => host.StartAsync(Ct));

        var uzenet = string.Join('\n', hiba.Failures);
        Assert.Contains(elvartKulcs, uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain(_szintetikusTitok, uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain(SzintetikusJelszo, uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NFR05_ELES_kornyezet_az_integracios_sik_endpointjaval_nem_indul()
    {
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Kornyezet"] = "ELES" });

        var hiba = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(Ct));

        Assert.Contains("gw.kkszb.gov.hu", Assert.Single(hiba.Failures), StringComparison.Ordinal);
    }

    [Fact]
    public async Task NFR05_ELES_kornyezet_az_eles_endpointtal_elindul()
    {
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Kornyezet"] = "ELES", ["Dwh:Endpoint"] = "https://gw.kkszb.gov.hu/interop/DWH/v1" });

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);
    }

    [Fact]
    public async Task NFR05_fejlesztoi_kornyezetben_a_TESZT_loopback_endpointtal_elindul()
    {
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Endpoint"] = "https://localhost:9443/DWHFileService" }, kornyezet: "Development");

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);
    }

    [Fact]
    public async Task NFR05_fejlesztoi_kornyezetben_sem_indul_az_ELES_loopback_endpointtal()
    {
        using var host = TesztHost.Epit(
            new Dictionary<string, string?> { ["Dwh:Kornyezet"] = "ELES", ["Dwh:Endpoint"] = "https://localhost:9443/DWHFileService" },
            kornyezet: "Development");

        var hiba = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(Ct));

        Assert.Contains("NFR-05", Assert.Single(hiba.Failures), StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR43_NFR10_rossz_formatumu_tokennel_nem_indul_es_a_token_nincs_az_uzenetben()
    {
        const string RosszToken = "szintetikus.nem-base64-!!.alairas";
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Token"] = RosszToken });

        var hiba = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync(Ct));

        var uzenet = Assert.Single(hiba.Failures);
        Assert.Contains("Dwh:Token", uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("nem-base64", uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Tobb_hibas_szekcional_minden_hiba_konfiguracios_hibakent_ismerheto_fel()
    {
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Kornyezet"] = "X", ["Feladat:LekerdezesiIdokozMp"] = "0" });

        var hiba = await Assert.ThrowsAnyAsync<Exception>(() => host.StartAsync(Ct));

        var hibak = WorkerHost.KonfiguracioHibak(hiba);
        Assert.Equal([typeof(DwhOptions), typeof(FeladatOptions)], hibak.Select(h => h.OptionsType).Order(Comparer<Type>.Create((a, b) => string.CompareOrdinal(a.Name, b.Name))));
    }

    [Fact]
    public void Nem_konfiguracios_kivetel_nem_konfiguracios_hiba()
    {
        Assert.Empty(WorkerHost.KonfiguracioHibak(new InvalidOperationException("x")));
        Assert.Empty(WorkerHost.KonfiguracioHibak(new AggregateException(new InvalidOperationException("x"))));
    }

    [Fact]
    public void A_figyelmeztetesi_napok_csokkeno_sorrendben_ismetles_nelkul()
    {
        var o = new ErtesitesOptions { TokenFigyelmeztetesNap = " 7, 30,14 ,30" };

        Assert.Equal([30, 14, 7], o.FigyelmeztetesiNapok());
    }

    [Fact]
    public void A_konfiguracios_hiba_naplo_kritikus_es_a_hibakat_sorolja()
    {
        var logger = new ListaLogger();
        var hiba = new OptionsValidationException(nameof(DwhOptions), typeof(DwhOptions), ["Dwh:Endpoint: abszolút https cím kell."]);

        WorkerHost.KonfiguracioHiba(logger, hiba);

        var (szint, esemeny, uzenet) = Assert.Single(logger.Bejegyzesek);
        Assert.Equal(LogLevel.Critical, szint);
        Assert.Equal(1001, esemeny);
        Assert.Contains("DwhOptions", uzenet, StringComparison.Ordinal);
        Assert.Contains("Dwh:Endpoint", uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void A_szolgaltatas_neve_es_a_kilepesi_kod()
    {
        Assert.Equal("IparkerDwh", WorkerHost.SzolgaltatasNev);
        Assert.NotEqual(0, WorkerHost.KonfiguracioHibaKilepesiKod);
    }

    [Fact]
    public void NFR10_R04_az_appsettings_json_ban_nincs_titok_es_endpoint()
    {
        using var dokumentum = JsonDocument.Parse(File.ReadAllText(TesztHost.AppSettings));
        var gyoker = dokumentum.RootElement;

        Assert.False(gyoker.TryGetProperty("ConnectionStrings", out _));
        var dwh = gyoker.GetProperty("Dwh");
        Assert.False(dwh.TryGetProperty("Token", out _));
        Assert.False(dwh.TryGetProperty("Endpoint", out _));
        Assert.False(dwh.TryGetProperty("Kornyezet", out _));
    }

    [Fact]
    public void Az_alapertekek_a_SPEC_10_szerintiek()
    {
        using var host = TesztHost.Epit();
        T Ertek<T>()
            where T : class => host.Services.GetRequiredService<IOptions<T>>().Value;

        var dwh = Ertek<DwhOptions>();
        Assert.Equal(("735638", "735638", "1.0", "1.0.622.0", 5, 300), (dwh.Pir, dwh.Felado, dwh.FajlVerzio, dwh.DeperszonVerzio, dwh.Feltoltes.MaxProbalkozas, dwh.FeltoltesIdokorlatMp));
        var utemezes = Ertek<UtemezesOptions>();
        Assert.Equal(("30 1 * * *", "0 20 * * *", "Europe/Budapest"), (utemezes.NapiKuldes, utemezes.StatuszLekerdezes, utemezes.Idozona));
        Assert.Equal(20, Ertek<FeladatOptions>().LekerdezesiIdokozMp);
        Assert.Equal(365, Ertek<CsomagtarOptions>().MegorzesNap);
        Assert.Equal(120, Ertek<DepersonOptions>().IdokorlatMp);
        Assert.Equal(25, Ertek<ErtesitesOptions>().Smtp.Port);
        Assert.Equal([30, 14, 7], Ertek<ErtesitesOptions>().FigyelmeztetesiNapok());
    }

    private sealed class ListaLogger : ILogger
    {
        public List<(LogLevel Szint, int Esemeny, string Uzenet)> Bejegyzesek { get; } = [];

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            Bejegyzesek.Add((logLevel, eventId.Id, formatter(state, exception)));
    }
}

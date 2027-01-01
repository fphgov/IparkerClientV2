using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Iparker.Dwh.Worker.Feldolgozas;
using Iparker.Dwh.Worker.Indulas;
using Iparker.Dwh.Worker.Utemezes;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A worker hostja a tesztekhez: a valódi <c>appsettings.json</c> alapértékei, fölöttük szintetikus, érvényes értékek
/// a kötelező (környezetenkénti vagy titkos) kulcsokra, és a teszt felülírásai. Titok nincs benne: a token futás közben
/// előállított szintetikus JWT, a CA-könyvtár egy ideiglenes, saját aláírású tanúsítvány.
/// </summary>
internal static class TesztHost
{
    private static readonly Lazy<string> _caKonyvtar = new(CaKonyvtartKeszit);

    /// <summary>A szintetikus token lejárata: távoli jövő, így a token érvényes.</summary>
    public static DateTimeOffset TokenLejarat { get; } = new(2099, 1, 1, 0, 0, 0, TimeSpan.Zero);

    /// <summary>Az alapértékek fölé kötelezően beállítandó kulcsok szintetikus értékkel.</summary>
    public static IReadOnlyDictionary<string, string?> Kotelezo { get; } = new Dictionary<string, string?>
    {
        ["ConnectionStrings:Iparker"] = "Server=sql.pelda.test;Database=iparker_teszt;Integrated Security=true;TrustServerCertificate=true",
        ["Dwh:Kornyezet"] = "TESZT",
        ["Dwh:Endpoint"] = "https://gw.int-kkszb.gov.hu/interop/DWH/v1",
        ["Dwh:Token"] = TesztJwt.Lejarattal(TokenLejarat),
        ["Dwh:TenantId"] = "11111111-2222-3333-4444-555555555555",
        ["Dwh:Tls:CaKonyvtar"] = _caKonyvtar.Value,
        ["Deperson:BaseUrl"] = "http://deperson.pelda.test:5001",
        ["Ertesites:Smtp:Host"] = "relay.pelda.test",
        ["Ertesites:Smtp:Felado"] = "iparker@pelda.test",
        ["Ertesites:Cimzettek:Uzemelteto"] = "uzem@pelda.test; uzem2@pelda.test",
        ["Ertesites:Cimzettek:Szakrendszergazda"] = "szakrg@pelda.test",
    };

    /// <summary>A Worker kimenetébe másolt <c>appsettings.json</c>.</summary>
    public static string AppSettings => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    /// <summary>A host a Program beállításaival; a <paramref name="felulir"/> <c>null</c> értéke törli a kulcsot.</summary>
    /// <param name="felulir">A konfiguráció felülírásai.</param>
    /// <param name="adatbazisLepesekkel">
    /// Az adatbázist igénylő indulási lépések (sémaverzió, megszakadt küldések) is fussanak; alapból kimaradnak, mert a
    /// tesztben nincs adatbázis.
    /// </param>
    /// <param name="utemezovel">Az ütemező (hosted service) is induljon; alapból kimarad, mert adatbázist ír.</param>
    /// <param name="feldolgozoval">A feladatfeldolgozó (hosted service) is induljon; alapból kimarad, mert adatbázist ír.</param>
    /// <param name="kornyezet">A host környezete (<c>Development</c>: NFR-05 loopback).</param>
    /// <param name="naplo">A naplóbejegyzések gyűjtője, ha a teszt nézi őket.</param>
    /// <param name="szolgaltatasok">A szolgáltatások további módosítása.</param>
    public static IHost Epit(
        IReadOnlyDictionary<string, string?>? felulir = null,
        bool adatbazisLepesekkel = false,
        bool utemezovel = false,
        bool feldolgozoval = false,
        string kornyezet = "Teszt",
        ListaNaplo? naplo = null,
        Action<IServiceCollection>? szolgaltatasok = null)
    {
        var ertekek = new Dictionary<string, string?>(Kotelezo, StringComparer.OrdinalIgnoreCase);
        foreach (var (kulcs, ertek) in felulir ?? new Dictionary<string, string?>())
        {
            ertekek[kulcs] = ertek;
        }

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = kornyezet,
            DisableDefaults = true,
        });
        builder.Configuration.AddJsonFile(AppSettings, optional: false);
        builder.Configuration.AddInMemoryCollection(ertekek);
        builder.Services.AddIparkerDwh(builder.Configuration);
        if (!adatbazisLepesekkel)
        {
            Eltavolit<SemaVerzioLepes>(builder.Services);
            Eltavolit<MegszakadtKuldesLepes>(builder.Services);
        }

        if (!utemezovel)
        {
            builder.Services.Remove(builder.Services.Single(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(Utemezo)));
        }

        if (!feldolgozoval)
        {
            builder.Services.Remove(builder.Services.Single(d => d.ServiceType == typeof(IHostedService) && d.ImplementationType == typeof(FeladatFeldolgozo)));
        }

        if (naplo is not null)
        {
            builder.Logging.AddProvider(naplo);
        }

        szolgaltatasok?.Invoke(builder.Services);
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        return builder.Build();
    }

    private static void Eltavolit<TLepes>(IServiceCollection services)
        where TLepes : IIndulasiLepes =>
        services.Remove(services.Single(d => d.ServiceType == typeof(IIndulasiLepes) && d.ImplementationType == typeof(TLepes)));

    // Saját aláírású CA egy ideiglenes könyvtárban (BR-65b); a teszt futásonként újat készít.
    private static string CaKonyvtartKeszit()
    {
        var konyvtar = Path.Combine(Path.GetTempPath(), "iparker-dwh-worker-teszt-ca-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(konyvtar);

        using var kulcs = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        var keres = new CertificateRequest("CN=Iparker Worker Teszt CA", kulcs, HashAlgorithmName.SHA256);
        keres.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        keres.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        var kezdet = TimeProvider.System.GetUtcNow();
        using var tanusitvany = keres.CreateSelfSigned(kezdet.AddDays(-1), kezdet.AddYears(1));
        File.WriteAllText(Path.Combine(konyvtar, "teszt-ca.pem"), tanusitvany.ExportCertificatePem());
        return konyvtar;
    }
}

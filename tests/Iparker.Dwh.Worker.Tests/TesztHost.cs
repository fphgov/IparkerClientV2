using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A worker hostja a tesztekhez: a valódi <c>appsettings.json</c> alapértékei, fölöttük szintetikus, érvényes értékek
/// a kötelező (környezetenkénti vagy titkos) kulcsokra, és a teszt felülírásai. Titok és valós cím nincs benne.
/// </summary>
internal static class TesztHost
{
    /// <summary>Az alapértékek fölé kötelezően beállítandó kulcsok szintetikus értékkel.</summary>
    public static IReadOnlyDictionary<string, string?> Kotelezo { get; } = new Dictionary<string, string?>
    {
        ["ConnectionStrings:Iparker"] = "Server=sql.pelda.test;Database=iparker_teszt;Integrated Security=true;TrustServerCertificate=true",
        ["Dwh:Kornyezet"] = "TESZT",
        ["Dwh:Endpoint"] = "https://gw.pelda.test/DWHFileService",
        ["Dwh:Token"] = "szintetikus-teszt-token",
        ["Dwh:TenantId"] = "11111111-2222-3333-4444-555555555555",
        ["Dwh:Tls:CaKonyvtar"] = Path.Combine(Path.GetTempPath(), "iparker-dwh-teszt-ca"),
        ["Deperson:BaseUrl"] = "http://deperson.pelda.test:5001",
        ["Ertesites:Smtp:Host"] = "relay.pelda.test",
        ["Ertesites:Smtp:Felado"] = "iparker@pelda.test",
        ["Ertesites:Cimzettek:Uzemelteto"] = "uzem@pelda.test; uzem2@pelda.test",
        ["Ertesites:Cimzettek:Szakrendszergazda"] = "szakrg@pelda.test",
    };

    /// <summary>A Worker kimenetébe másolt <c>appsettings.json</c>.</summary>
    public static string AppSettings => Path.Combine(AppContext.BaseDirectory, "appsettings.json");

    /// <summary>A host a Program beállításaival; a <paramref name="felulir"/> <c>null</c> értéke törli a kulcsot.</summary>
    public static IHost Epit(IReadOnlyDictionary<string, string?>? felulir = null)
    {
        var ertekek = new Dictionary<string, string?>(Kotelezo, StringComparer.OrdinalIgnoreCase);
        foreach (var (kulcs, ertek) in felulir ?? new Dictionary<string, string?>())
        {
            ertekek[kulcs] = ertek;
        }

        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings
        {
            EnvironmentName = "Teszt",
            DisableDefaults = true,
        });
        builder.Configuration.AddJsonFile(AppSettings, optional: false);
        builder.Configuration.AddInMemoryCollection(ertekek);
        builder.Services.AddIparkerDwh(builder.Configuration);
        builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));
        return builder.Build();
    }
}

using Iparker.Dwh.Worker;
using Iparker.Dwh.Worker.Indulas;

// A worker belépési pontja (SPEC 9.4). Ugyanaz a build fut konzolként, konténerben és Windows Service-ként (NFR-42).
// Hibás konfigurációnál (SPEC 10, ValidateOnStart) és sikertelen indulási ellenőrzésnél (9.4/5) az indulás érthető
// üzenettel, nem nulla kilépési kóddal áll le.
// A tartalomgyökér a program könyvtára, így az appsettings.json bárhonnan indítva megvan (konzol, konténer, szolgáltatás).
var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { Args = args, ContentRootPath = AppContext.BaseDirectory });
builder.Services.AddWindowsService(o => o.ServiceName = WorkerHost.SzolgaltatasNev);
builder.Services.AddIparkerDwh(builder.Configuration);

// A DI-gráf hibája (hiányzó regisztráció) már a Build()-nél derüljön ki, minden környezetben.
builder.ConfigureContainer(new DefaultServiceProviderFactory(new ServiceProviderOptions { ValidateOnBuild = true, ValidateScopes = true }));

using var host = builder.Build();
try
{
    // A RunAsync hibánál is eldobná a hostot; így a naplózás a catch ágban még működik, az eldobás a using dolga.
    await host.StartAsync();
    await host.WaitForShutdownAsync();
    return 0;
}
catch (Exception ex) when (WorkerHost.KonfiguracioHibak(ex) is { Count: > 0 } hibak)
{
    // Csak a konfigurációs hiba kezelt itt; minden más kivétel a host szokásos hibakezelésére marad.
    var logger = host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(WorkerHost.SzolgaltatasNev);
    foreach (var hiba in hibak)
    {
        WorkerHost.KonfiguracioHiba(logger, hiba);
    }

    return WorkerHost.KonfiguracioHibaKilepesiKod;
}
catch (IndulasiHibaException ex)
{
    // Sikertelen indulási ellenőrzés (SPEC 9.4/5): környezet, CA-könyvtár, sémaverzió, adatbázis.
    WorkerHost.IndulasiHiba(host.Services.GetRequiredService<ILoggerFactory>().CreateLogger(WorkerHost.SzolgaltatasNev), ex);
    return WorkerHost.IndulasiHibaKilepesiKod;
}

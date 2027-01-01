using Iparker.Dwh.Worker;
using Iparker.Dwh.Worker.Indulas;
using Iparker.Dwh.Worker.Szivveres;
using Microsoft.AspNetCore.Builder;

// A worker belépési pontja (SPEC 9.4). Ugyanaz a build fut konzolként, konténerben és Windows Service-ként (NFR-42).
// Hibás konfigurációnál (SPEC 10, ValidateOnStart) és sikertelen indulási ellenőrzésnél (9.4/5) az indulás érthető
// üzenettel, nem nulla kilépési kóddal áll le.
// A tartalomgyökér a program könyvtára, így az appsettings.json bárhonnan indítva megvan (konzol, konténer, szolgáltatás).
// A webes host csak a /health végpont miatt kell (9.4/7, 0.23); a Kestrel csak a loopback címen figyel (NFR-13).
var builder = WebApplication.CreateSlimBuilder(new WebApplicationOptions { Args = args, ContentRootPath = AppContext.BaseDirectory });

// A Docker HEALTHCHECK (0.23): a futó worker /health végpontjának lekérdezése, host indítása nélkül.
if (HealthProba.Kert(args))
{
    return await HealthProba.FuttatAsync(builder.Configuration, Console.Out, CancellationToken.None);
}

builder.Services.AddWindowsService(o => o.ServiceName = WorkerHost.SzolgaltatasNev);
builder.Services.AddIparkerDwh(builder.Configuration);

// A DI-gráf hibája (hiányzó regisztráció) már a Build()-nél derüljön ki, minden környezetben.
builder.Host.UseDefaultServiceProvider(o =>
{
    o.ValidateOnBuild = true;
    o.ValidateScopes = true;
});

await using var host = builder.Build();
WorkerHost.Vegpontok(host);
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

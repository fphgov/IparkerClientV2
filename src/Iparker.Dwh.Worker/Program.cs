// Minimális host; a konfiguráció, az ütemező és a feladatfeldolgozó a T-3.2 – T-3.5 feladatokban készül.
var builder = Host.CreateApplicationBuilder(args);

using var host = builder.Build();
await host.RunAsync();

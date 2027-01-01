using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace Iparker.Dwh.Worker.Szivveres;

/// <summary>
/// A <c>/health</c> ellenőrzése (SPEC 9.4/7, NFR-31, 0.23): egészséges, ha az utolsó sikeres szívverés legfeljebb 3 perces.
/// A válasz csak az állapotot adja (<c>Healthy</c> / <c>Unhealthy</c>), konfigurációt és hibarészletet nem.
/// </summary>
internal sealed class SzivveresHealthCheck(SzivveresFigyelo figyelo) : IHealthCheck
{
    /// <summary>Az ellenőrzés neve.</summary>
    public const string Nev = "szivveres";

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default) =>
        Task.FromResult(figyelo.Egeszseges ? HealthCheckResult.Healthy() : HealthCheckResult.Unhealthy());
}

namespace Iparker.Dwh.Core.Szivveres;

/// <summary>A <c>WorkerAllapot</c> tábla (SPEC 8.2) írása a szívveréshez (9.4/4).</summary>
public interface IWorkerAllapotRepository
{
    /// <summary>
    /// Beszúrja vagy frissíti a példány sorát. Csak a <see cref="WorkerAllapotJelentes"/> oszlopait írja; a
    /// gateway-tanúsítvány és a kapcsolatteszt oszlopai változatlanok maradnak (0.23).
    /// </summary>
    Task FrissitAsync(WorkerAllapotJelentes jelentes, CancellationToken cancellationToken);
}

using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// A DWH szerinti utolsó sikeres intervallum (<c>[A, B]</c>, BR-58, BR-59) és a forrása.
/// </summary>
/// <param name="Idoszak">Az intervallum.</param>
/// <param name="Forras">Honnan ismert (BR-58, FR-21).</param>
/// <param name="Uzenet">A DWH nyers üzenete vagy a forrás leírása; az eseménybe kerül (BR-59b). Személyes adat nem.</param>
public sealed record DwhIntervallum(KuldesiIdoszak Idoszak, IntervallumForrasa Forras, string? Uzenet);

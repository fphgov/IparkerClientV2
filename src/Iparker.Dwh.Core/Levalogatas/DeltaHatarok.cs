using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Levalogatas;

/// <summary>
/// A delta-szűrés félig nyitott határai (BR-10a): <c>UtolsoModDatuma &gt;= Tol AND UtolsoModDatuma &lt; IgPlus1</c>.
/// A <c>BETWEEN @tol AND @ig</c> forma tilos, mert <c>datetime</c> oszlopon elhagyja az utolsó nap módosításait (R-01).
/// </summary>
/// <param name="Tol">Az időszak első napja, 00:00.</param>
/// <param name="IgPlus1">Az időszak utolsó napját követő nap, 00:00 (kizárt határ).</param>
public readonly record struct DeltaHatarok(DateTime Tol, DateTime IgPlus1)
{
    /// <summary>A küldési időszak határai (BR-10a).</summary>
    public static DeltaHatarok Idoszakbol(KuldesiIdoszak idoszak) => new(
        idoszak.Tol.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified),
        idoszak.Ig.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified));
}

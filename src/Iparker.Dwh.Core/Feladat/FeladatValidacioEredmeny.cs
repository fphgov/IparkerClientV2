using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A feladat-validáció (FR-19) eredménye.
/// </summary>
public abstract record FeladatValidacioEredmeny
{
    private FeladatValidacioEredmeny()
    {
    }

    /// <summary>
    /// A feladat érvényes.
    /// </summary>
    /// <param name="Idoszak">
    /// A feladat időszaka, ahol értelmezett: pótló és dry-run küldésnél a BR-10 szerint számolt (vagy a kért),
    /// újraküldésnél az utolsó sikeres küldésé (BR-40), lánc-igazításnál a DWH szerinti. A felület a varázsló 3.
    /// lépésében mutatja (11.2).
    /// </param>
    public sealed record Ervenyes(KuldesiIdoszak? Idoszak = null) : FeladatValidacioEredmeny;

    /// <summary>
    /// A feladat érvénytelen.
    /// </summary>
    /// <param name="Okok">Az okok, legalább egy, a vizsgálat sorrendjében.</param>
    public sealed record Ervenytelen(IReadOnlyList<FeladatHibaOka> Okok) : FeladatValidacioEredmeny;
}

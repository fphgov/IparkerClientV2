using Iparker.Dwh.Core.Egyeztetes;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Egy <c>KuldesFeladat</c> validáláshoz szükséges része (8.2): a típus, a forrás, az adatkör, az indoklás és a
/// <c>Parameterek</c> JSON típusos mezői. A JSON beolvasása a hívó dolga.
/// </summary>
/// <param name="Tipus">A feladat típusa.</param>
/// <param name="Forras">Ütemezett vagy kézi.</param>
/// <param name="AdatkorId">A <c>KuldesLog.AdatkorId</c>; <see langword="null"/>, ha nincs megadva.</param>
/// <param name="Indoklas">A kérő indoklása.</param>
/// <param name="KuldesLogId">Az érintett küldés (<c>StatuszLekerdezes</c>, <c>Ujrakuldes</c>, <c>KuldesLezarasa</c>).</param>
/// <param name="Tol">
/// Az időszak eleje: admin dry-runnál a kért időszak (FR-12), lánc-igazításnál a DWH szerinti utolsó sikeres időszak
/// (FR-21).
/// </param>
/// <param name="Ig">Az időszak vége, a <paramref name="Tol"/> párja.</param>
/// <param name="DwhForras">Lánc-igazításnál a DWH szerinti időszak forrása (FR-21, kötelező).</param>
/// <param name="ElonezetFeladatId">
/// Lánc-igazításnál a jóváhagyott előnézet feladata; ha meg van adva, a feladat a végrehajtás, különben az előnézet
/// (BR-59d).
/// </param>
public sealed record FeladatKeres(
    FeladatTipus Tipus,
    FeladatForras Forras,
    int? AdatkorId = null,
    string? Indoklas = null,
    int? KuldesLogId = null,
    DateOnly? Tol = null,
    DateOnly? Ig = null,
    IntervallumForrasa? DwhForras = null,
    int? ElonezetFeladatId = null);

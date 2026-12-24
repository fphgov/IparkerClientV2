using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Egy küldés a feladat-validációhoz (FR-19): a <c>KuldesLog</c> sorának a döntéshez szükséges része.
/// </summary>
/// <param name="KuldesLogId">A küldés; a nagyobb azonosító a későbbi küldés.</param>
/// <param name="AdatkorId">A küldés adatköre.</param>
/// <param name="Idoszak">A küldés időszaka.</param>
/// <param name="FolyamatStatuszId">A küldés jelenlegi állapota (6.9).</param>
/// <param name="UzenetAzonosito">A DWH <c>documentId</c>-ja, ha van.</param>
/// <param name="FeltoltesKozbenMegszakadt">
/// 901-es küldésnél: a 2-es állapotból (feltöltés közben) szakadt-e meg, és a lánc admin döntésre vár (BR-55). A hívó
/// a <c>KuldesLogEsemeny</c> alapján tölti; eseménynapló nélkül <see langword="true"/>; ha a csomagnév szerinti
/// lekérdezés szerint a DWH nem ismeri a csomagot, <see langword="false"/> (SPEC 0.11).
/// </param>
public sealed record FeladatKuldes(
    int KuldesLogId,
    int AdatkorId,
    KuldesiIdoszak Idoszak,
    int FolyamatStatuszId,
    string? UzenetAzonosito = null,
    bool FeltoltesKozbenMegszakadt = false);

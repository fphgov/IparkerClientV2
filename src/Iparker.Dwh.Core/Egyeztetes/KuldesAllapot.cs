using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Egy adatkör egy küldése az egyeztetéshez (6.9a): a <c>KuldesLog</c> sorának a döntéshez szükséges része.
/// </summary>
/// <param name="KuldesLogId">A küldés; a nagyobb azonosító a későbbi küldés.</param>
/// <param name="Idoszak">A küldés időszaka (<c>IdoszakEleje</c>, <c>IdoszakVege</c>).</param>
/// <param name="FolyamatStatuszId">A küldés jelenlegi állapota (6.9).</param>
/// <param name="Checksum">
/// A <c>KuldesLog.Checksum</c>; üres csomagnál a láncot nem léptető, előző érték (BR-22). <see langword="null"/>, ha nincs
/// tárolva (régi rekord, R-08).
/// </param>
/// <param name="UzenetAzonosito">A DWH <c>documentId</c>-ja, ha van.</param>
public sealed record KuldesAllapot(
    int KuldesLogId,
    KuldesiIdoszak Idoszak,
    int FolyamatStatuszId,
    string? Checksum,
    string? UzenetAzonosito);

using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Egy új küldés adatai a <c>KuldesLog</c> sor létrehozásához. A sor 1-es állapottal (csomagelőkészítés) jön létre
/// (6.9); a <c>KuldesIdopontja</c>-t a repó tölti ki.
/// </summary>
/// <param name="AdatkorId">Az adatkör (<c>AdatkorTipus</c>).</param>
/// <param name="Idoszak">A küldési időszak (BR-10).</param>
/// <param name="KuldesSorszama">A csomagverzió (BR-14, <see cref="Formazas.CsomagVerzio"/>).</param>
/// <param name="FeladasAzonosito">A feladás azonosítója.</param>
/// <param name="Fajlnev">A csomagnév, ha már ismert.</param>
/// <param name="Checksum">A <c>KuldesLog.Checksum</c> értéke, ha már ismert (BR-22).</param>
/// <param name="Ures">Üres csomag (BR-21).</param>
public sealed record UjKuldesLog(
    int AdatkorId,
    KuldesiIdoszak Idoszak,
    int KuldesSorszama,
    Guid FeladasAzonosito,
    string? Fajlnev = null,
    string? Checksum = null,
    bool Ures = false);

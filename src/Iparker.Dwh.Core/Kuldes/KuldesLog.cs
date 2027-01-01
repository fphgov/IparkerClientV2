namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Egy küldés: a <c>KuldesLog</c> sora (SPEC 8.1). A modell nullable, mert a régi és az első vagy üres küldések
/// rekordjaiban ezek a mezők hiányozhatnak (R-08). Az időpontok az adatbázisban tárolt helyi idők (Europe/Budapest,
/// SPEC 8, 0.14), időzóna-jelölés nélkül.
/// </summary>
/// <param name="Id">Az azonosító; a nagyobb a későbbi küldés.</param>
/// <param name="IdoszakEleje">Az időszak első napja (<c>tol</c>).</param>
/// <param name="IdoszakVege">Az időszak utolsó napja (<c>ig</c>); régi rekordban hiányozhat.</param>
/// <param name="KuldesSorszama">A csomagverzió (BR-14), 0 = első.</param>
/// <param name="Checksum">
/// A checksum (BR-30, BR-22); hiányzik, ha a rekord NULL-t vagy az oszlop <c>'null'</c> szöveges alapértékét tárolja (8.1).
/// </param>
/// <param name="Fajlnev">A csomagnév.</param>
/// <param name="Ures">Üres csomag (BR-21).</param>
/// <param name="FolyamatStatuszId">Az állapot (6.9).</param>
/// <param name="UzenetAzonosito">A DWH <c>documentId</c>-ja.</param>
/// <param name="FeladasAzonosito">A feladás GUID-ja szövegként, ahogy tárolva van.</param>
/// <param name="FeladasIdopontja">A feltöltés ideje.</param>
/// <param name="VarakozasiIdo">A DWH <c>varhatoAllapotValtozasSec</c> értéke.</param>
/// <param name="AdatkorId">Az adatkör (<c>AdatkorTipus</c>: 3 szállás, 6 üzlet).</param>
/// <param name="KuldesIdopontja">A rekord létrehozásának ideje.</param>
public sealed record KuldesLog(
    int Id,
    DateOnly IdoszakEleje,
    DateOnly? IdoszakVege,
    int KuldesSorszama,
    string? Checksum,
    string? Fajlnev,
    bool Ures,
    int FolyamatStatuszId,
    string? UzenetAzonosito,
    string FeladasAzonosito,
    DateTime? FeladasIdopontja,
    int? VarakozasiIdo,
    int AdatkorId,
    DateTime? KuldesIdopontja);

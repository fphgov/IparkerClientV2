namespace Iparker.Dwh.Core.Allapot;

/// <summary>
/// A <c>KuldesLog.FolyamatStatuszId</c> értékei (SPEC 6.9, D-14). A kódok a meglévő adatokkal és a
/// <c>FolyamatStatusz</c> táblával kompatibilisek (D-06); a kódban mindig ezekre a konstansokra hivatkozunk, számra
/// nem.
/// </summary>
public static class FolyamatStatusz
{
    /// <summary>0 – Üzenetfeldolgozás folyamatban (DWH).</summary>
    public const int Feldolgozas = 0;

    /// <summary>1 – Csomagelőkészítés (helyi).</summary>
    public const int Csomagelokeszites = 1;

    /// <summary>2 – Küldés indítása, a feltöltés folyamatban (helyi).</summary>
    public const int KuldesInditasa = 2;

    /// <summary>3 – Sikeres csomagfeltöltés, az átvételi elismervény megvan (helyi).</summary>
    public const int Feltoltve = 3;

    /// <summary>4 – Sikeres státuszlekérdezés hibával (régi, helyi). Csak olvasásra; új kód nem írja.</summary>
    public const int RegiStatuszHibaval = 4;

    /// <summary>5 – Sikeres hibalekérdezés (régi, helyi). Csak olvasásra; új kód nem írja.</summary>
    public const int RegiHibaLekerdezve = 5;

    /// <summary>6 – Sikeres feltöltés figyelmeztetéssel (DWH vagy helyi, BR-50b, BR-63). Sikeres (BR-54).</summary>
    public const int Figyelmeztetes = 6;

    /// <summary>50 – Sikeres adatátadás (DWH). Sikeres (BR-54).</summary>
    public const int Sikeres = 50;

    /// <summary>60 – Sikertelen feltöltés. <b>Helyi</b> jelentésű (BR-50a, D-14).</summary>
    public const int SikertelenFeltoltes = 60;

    /// <summary>203 – Hibás idő intervallum (DWH SSIS). Az egyeztetés forrása (BR-58, BR-59).</summary>
    public const int HibasIdoIntervallum = 203;

    /// <summary>210 – A csomag hibás (DWH SSIS): legalább egy nem figyelmeztető hiba (BR-63).</summary>
    public const int CsomagHibas = 210;

    /// <summary>901 – Megszakadt (új, helyi, BR-55).</summary>
    public const int Megszakadt = 901;

    /// <summary>902 – Kézzel vagy egyeztetéssel elvetve (új, helyi; FR-15, BR-59).</summary>
    public const int Elvetve = 902;

    /// <summary>903 – Bizonytalan kimenetel: a feltöltés elindult, válasz nem jött (új, helyi; BR-57).</summary>
    public const int Bizonytalan = 903;

    /// <summary>999 – Ismeretlen DWH státusz (új, BR-50a2). A nyers státuszszöveg az eseménybe kerül.</summary>
    public const int Ismeretlen = 999;

    /// <summary>
    /// A kód szerepel-e a SPEC 6.9 táblázataiban (a <c>FolyamatStatusz</c> tábla a migráció után).
    /// </summary>
    public static bool Ervenyes(int kod) => OsztalyVagyNull(kod) is not null;

    /// <summary>
    /// A kód osztálya a SPEC 6.9 táblázatai szerint.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A kód nem szerepel a 6.9 táblázataiban.</exception>
    public static StatuszOsztaly Osztaly(int kod) =>
        OsztalyVagyNull(kod)
        ?? throw new ArgumentOutOfRangeException(nameof(kod), kod, "Ismeretlen FolyamatStatusz-kód (SPEC 6.9).");

    /// <summary>
    /// Sikeres-e a küldés a lánc szempontjából: a 6 és az 50 egyenértékű (BR-54).
    /// </summary>
    public static bool SikeresE(int kod) => kod is Sikeres or Figyelmeztetes;

    /// <summary>
    /// Folyamatban van-e a küldés (1, 2, 3, 0): ilyenkor új küldés nem indul (BR-51). A 903 nem ilyen: utána új
    /// küldés indulhat, és az egyeztetés rendezi (6.9a).
    /// </summary>
    public static bool FolyamatbanE(int kod) => kod is Csomagelokeszites or KuldesInditasa or Feltoltve or Feldolgozas;

    /// <summary>
    /// A DWH ellenőrző lépéseinek és SSIS-ének hibakódja (6.9: 10–49, 51–59, 61, 200–206, 210). Az 50 sikeres, a 60
    /// helyi (BR-50a). Hogy a katalógus mely kódjai léteznek ténylegesen, és mi lesz 999, a DWH-státusz értelmezése dönti el
    /// (BR-50a2, T-1.11).
    /// </summary>
    public static bool DwhHibakodE(int kod) =>
        kod is (>= 10 and <= 59 and not Sikeres) or 61 or (>= 200 and <= 206) or CsomagHibas;

    /// <summary>
    /// A DWH-státusz feldolgozásából eredő hibás, lezárt állapot: DWH hibakód, 999, vagy 60, ha a DWH mégis azt adná
    /// (BR-50a).
    /// </summary>
    public static bool DwhHibasE(int kod) => DwhHibakodE(kod) || kod is Ismeretlen or SikertelenFeltoltes;

    private static StatuszOsztaly? OsztalyVagyNull(int kod) => kod switch
    {
        Csomagelokeszites or KuldesInditasa or Feltoltve or Feldolgozas => StatuszOsztaly.Folyamatban,
        RegiStatuszHibaval or RegiHibaLekerdezve => StatuszOsztaly.Regi,
        Figyelmeztetes or Sikeres => StatuszOsztaly.Sikeres,
        Bizonytalan => StatuszOsztaly.Egyeztetesre,
        SikertelenFeltoltes or Megszakadt or Elvetve or Ismeretlen => StatuszOsztaly.Hibas,
        _ when DwhHibakodE(kod) => StatuszOsztaly.Hibas,
        _ => null,
    };
}

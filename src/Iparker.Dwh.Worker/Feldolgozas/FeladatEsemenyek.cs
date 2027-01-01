namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A feladatfeldolgozó naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok az üzemeltetési leírásban (T-7.5).
/// </summary>
public static class FeladatEsemenyek
{
    /// <summary>A feldolgozó elindult, a lekérdezési időközzel (<c>Information</c>).</summary>
    public const int Indult = 1201;

    /// <summary>A feladat sikeresen lefutott (<c>Information</c>).</summary>
    public const int Kesz = 1202;

    /// <summary>A végrehajtó hibával zárta a feladatot (<c>Warning</c>; a végrehajtó maga naplózza a részleteket).</summary>
    public const int Hibas = 1203;

    /// <summary>A feladat a végrehajtás előtti ellenőrzéskor érvénytelen (FR-19) vagy a paraméterei hibásak (<c>Warning</c>).</summary>
    public const int Ervenytelen = 1204;

    /// <summary>A feladattípusnak nincs végrehajtója ebben a verzióban (<c>Warning</c>).</summary>
    public const int NincsVegrehajto = 1205;

    /// <summary>A végrehajtás váratlan hibával állt le; a feladat <c>Hibas</c> (<c>Error</c>, riasztási pont).</summary>
    public const int Kivetel = 1206;

    /// <summary>A worker leállítása megszakította a végrehajtást (<c>Warning</c>).</summary>
    public const int Megszakitva = 1207;

    /// <summary>A lezárás nem íródott ki, mert a feladat közben már nem futott (<c>Error</c>, riasztási pont).</summary>
    public const int NemZarhatoLe = 1208;

    /// <summary>A küldési zár foglalt (BR-70); a feladatok várnak (<c>Warning</c> az első alkalommal, utána <c>Debug</c>).</summary>
    public const int ZarFoglalt = 1209;

    /// <summary>A küldési zár felszabadult, a feldolgozás folytatódik (<c>Information</c>).</summary>
    public const int ZarFelszabadult = 1210;

    /// <summary>A kör adatbázis- vagy zárhiba miatt elmaradt; a következő körben újrapróbálja (<c>Warning</c>).</summary>
    public const int KorSikertelen = 1211;
}

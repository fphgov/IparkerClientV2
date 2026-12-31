namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// Az indulás naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok az üzemeltetési leírásban (T-7.5).
/// </summary>
public static class IndulasEsemenyek
{
    /// <summary>Hibás konfiguráció: a worker nem indul (<c>Critical</c>, riasztási pont).</summary>
    public const int KonfiguracioHiba = 1001;

    /// <summary>Sikertelen indulási ellenőrzés: a worker nem indul (<c>Critical</c>, riasztási pont).</summary>
    public const int EllenorzesHiba = 1002;

    /// <summary>A DWH token lejárt (<c>Error</c>, riasztási pont, FR-43).</summary>
    public const int TokenLejart = 1003;

    /// <summary>A DWH token a figyelmeztetési küszöbön belül lejár (<c>Warning</c>, FR-43).</summary>
    public const int TokenHamarosanLejar = 1004;

    /// <summary>A DWH token érvényes (<c>Information</c>).</summary>
    public const int TokenErvenyes = 1005;

    /// <summary>1-es állapotból megszakadt küldés (<c>Warning</c>, BR-55): a következő küldés folytatódhat.</summary>
    public const int MegszakadtElokeszites = 1006;

    /// <summary>Futó feladat lezárva a worker leállása miatt (<c>Warning</c>, BR-55).</summary>
    public const int FeladatLezarva = 1007;

    /// <summary>A küldési zár foglalt, a megszakadt küldések felismerése kimaradt (<c>Warning</c>, BR-55).</summary>
    public const int MegszakadtZarFoglalt = 1008;

    /// <summary>2-es állapotból megszakadt küldés (<c>Error</c>, riasztási pont, BR-55): admin döntés kell (FR-15, 14.4).</summary>
    public const int MegszakadtFeltoltes = 1009;

    /// <summary>A küldés állapota a felismerés közben megváltozott, nem lett 901 (<c>Warning</c>, BR-71).</summary>
    public const int MegszakadtUtkozes = 1010;

    /// <summary>Az indulási ellenőrzések rendben (<c>Information</c>).</summary>
    public const int EllenorzesKesz = 1011;

    /// <summary>A gateway CA-könyvtára betöltve (<c>Information</c>, BR-65b).</summary>
    public const int CaKonyvtarBetoltve = 1012;

    /// <summary>A séma a várt verzión van (<c>Information</c>, D-13).</summary>
    public const int SemaRendben = 1013;
}

namespace Iparker.Dwh.Worker.Utemezes;

/// <summary>
/// Az ütemező naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok az üzemeltetési leírásban (T-7.5).
/// </summary>
public static class UtemezoEsemenyek
{
    /// <summary>Az ütemezés elindult, a következő időponttal (<c>Information</c>).</summary>
    public const int Indult = 1101;

    /// <summary>Ütemezett feladat beszúrva (<c>Information</c>).</summary>
    public const int Beszurva = 1102;

    /// <summary>A napra már volt ütemezett feladat, nem szúrt be újat (<c>Information</c>, idempotens).</summary>
    public const int MarVolt = 1103;

    /// <summary>Induláskor pótolt, aznap már elmúlt időpont (<c>Warning</c>, 0.19).</summary>
    public const int Potolva = 1104;

    /// <summary>A beszúrás sikertelen (adatbázis-hiba), újrapróbálja (<c>Warning</c>).</summary>
    public const int BeszurasSikertelen = 1105;

    /// <summary>Az üzleti nap ütemezett feladata kimaradt (<c>Error</c>, riasztási pont).</summary>
    public const int Kimaradt = 1106;

    /// <summary>A cron kifejezésnek nincs több időpontja (<c>Warning</c>).</summary>
    public const int NincsTobbIdopont = 1107;
}

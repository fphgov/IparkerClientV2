namespace Iparker.Dwh.Worker.Szivveres;

/// <summary>
/// A szívverés naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok az üzemeltetési leírásban (T-7.5).
/// </summary>
public static class SzivveresEsemenyek
{
    /// <summary>A szívverés elindult, a példány nevével és verziójával (<c>Information</c>).</summary>
    public const int Indult = 1401;

    /// <summary>A szívverés írása sikertelen (adatbázis-hiba); egy hibasorozatból csak az első (<c>Warning</c>).</summary>
    public const int Sikertelen = 1402;

    /// <summary>Hibasorozat után újra sikeres (<c>Information</c>).</summary>
    public const int Helyreallt = 1403;
}

namespace Iparker.Dwh.Infrastructure.Ertesites;

/// <summary>Az értesítő stabil naplóesemény-azonosítói (NFR-30); a <see cref="Sikertelen"/> riasztási pont.</summary>
public static class ErtesitesEsemenyek
{
    /// <summary>Az értesítés nem ment ki (elérhetetlen vagy elutasító relay, időtúllépés).</summary>
    public const int Sikertelen = 2101;

    /// <summary>A csoportokhoz nincs beállított cím.</summary>
    public const int NincsCimzett = 2102;

    /// <summary>Az értesítés kiment.</summary>
    public const int Elkuldve = 2103;
}

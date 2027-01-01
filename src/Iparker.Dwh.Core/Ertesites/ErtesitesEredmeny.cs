namespace Iparker.Dwh.Core.Ertesites;

/// <summary>Egy értesítés kimenete (NFR-23). A sikertelen értesítés nem hiba a küldés szempontjából, csak jelzés.</summary>
public enum ErtesitesKimenet
{
    /// <summary>A relay átvette a levelet.</summary>
    Elkuldve,

    /// <summary>A kért csoportokhoz nincs beállított cím; levél nem ment.</summary>
    NincsCimzett,

    /// <summary>A küldés nem sikerült (elérhetetlen vagy elutasító relay, időtúllépés).</summary>
    Sikertelen,
}

/// <summary>Egy értesítés eredménye; a hívó ebből jelzi a Rendszer oldalon a hibát (NFR-23).</summary>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="Ok">Sikertelen küldésnél az ok rövid leírása; egyébként <see langword="null"/>.</param>
public sealed record ErtesitesEredmeny(ErtesitesKimenet Kimenet, string? Ok)
{
    /// <summary>A relay átvette a levelet.</summary>
    public static ErtesitesEredmeny Elkuldve { get; } = new(ErtesitesKimenet.Elkuldve, null);

    /// <summary>Nincs beállított cím.</summary>
    public static ErtesitesEredmeny NincsCimzett { get; } = new(ErtesitesKimenet.NincsCimzett, null);

    /// <summary>Sikertelen küldés az okkal.</summary>
    public static ErtesitesEredmeny Sikertelen(string ok)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ok);
        return new(ErtesitesKimenet.Sikertelen, ok);
    }
}

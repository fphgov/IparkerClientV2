namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A <c>KuldesFeladat.Allapot</c> értékei (8.2). A szövegek a webes admin modullal közös szerződés részei (8.3).
/// </summary>
public static class FeladatAllapot
{
    /// <summary>Sorban vár a feldolgozásra.</summary>
    public const string Varakozik = "Varakozik";

    /// <summary>A worker feldolgozza.</summary>
    public const string Fut = "Fut";

    /// <summary>Sikeresen lefutott.</summary>
    public const string Kesz = "Kesz";

    /// <summary>Hibával zárult, vagy a végrehajtás előtti újravalidálás elutasította (FR-19).</summary>
    public const string Hibas = "Hibas";

    /// <summary>Az indítója vagy egy admin visszavonta (FR-17).</summary>
    public const string Visszavonva = "Visszavonva";

    /// <summary>
    /// Visszavonható-e a feladat: csak a <see cref="Varakozik"/> állapotú (FR-17, 8.3).
    /// </summary>
    /// <param name="allapot">A feladat jelenlegi állapota.</param>
    public static bool Visszavonhato(string? allapot) => string.Equals(allapot, Varakozik, StringComparison.Ordinal);
}

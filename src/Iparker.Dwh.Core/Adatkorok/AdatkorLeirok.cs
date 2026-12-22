namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>A küldött adatkörök leírói (6.1, BR-01).</summary>
public static class AdatkorLeirok
{
    /// <summary>Szálláshely, AdatkorId = 3.</summary>
    public static AdatkorLeiro Szallas { get; } = SzallasLeirok.Letrehoz();

    /// <summary>Üzlet, AdatkorId = 6.</summary>
    public static AdatkorLeiro Uzlet { get; } = UzletLeirok.Letrehoz();

    public static IReadOnlyList<AdatkorLeiro> Osszes { get; } = [Szallas, Uzlet];
}

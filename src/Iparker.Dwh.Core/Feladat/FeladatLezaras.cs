namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Egy futó feladat lezárása (8.2): a végállapot, az eredményüzenet és az érintett küldés.
/// </summary>
/// <param name="Allapot"><see cref="FeladatAllapot.Kesz"/> vagy <see cref="FeladatAllapot.Hibas"/>.</param>
/// <param name="Uzenet">Az <c>EredmenyUzenet</c>; személyes adat és titok nem lehet benne (NFR-30).</param>
/// <param name="KuldesLogId">A feladat által létrehozott vagy érintett küldés.</param>
public sealed record FeladatLezaras(string Allapot, string Uzenet, int? KuldesLogId = null)
{
    /// <summary>Sikeres-e.</summary>
    public bool Sikeres => string.Equals(Allapot, FeladatAllapot.Kesz, StringComparison.Ordinal);

    /// <summary>Sikeres végrehajtás.</summary>
    public static FeladatLezaras Kesz(string uzenet, int? kuldesLogId = null) => new(FeladatAllapot.Kesz, uzenet, kuldesLogId);

    /// <summary>Sikertelen vagy elutasított végrehajtás.</summary>
    public static FeladatLezaras Hibas(string uzenet, int? kuldesLogId = null) => new(FeladatAllapot.Hibas, uzenet, kuldesLogId);
}

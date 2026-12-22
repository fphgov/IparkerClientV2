namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// A csomagbeli napló (<c>.log</c>) oszlopai (BR-09). A napló fejléc nélküli, az oszlopnevek csak a
/// spec-megfelelőséghez kellenek (15.2).
/// </summary>
public static class NaploLeiro
{
    public const string Nev = "naplo";

    public static IReadOnlyList<(string Nev, DwhTipus Tipus)> Oszlopok { get; } =
    [
        ("fajlnev", DwhTipus.Karakteres),
        ("idoszak_tol", DwhTipus.Datum),
        ("idoszak_ig", DwhTipus.Datum),
        ("sor_db", DwhTipus.Numerikus),
    ];
}

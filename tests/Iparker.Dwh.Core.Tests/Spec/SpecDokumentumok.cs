namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>
/// A <c>docs/spec/</c> alatti xlsx-ek beolvasása (15.2). A fájlnévben a verzió: új specverziónál
/// a fájlt és ezt a nevet kell cserélni, a teszt megmutatja, mit kell a leírókban módosítani (NFR-40).
/// </summary>
internal static class SpecDokumentumok
{
    public const string UzletiMelleklet = "asp2-0_dwh_uzleti_specifikacio_iparker_601_melleklet_v3.1.xlsx";

    public const string FieldMappingDokumentum = "dwh_deperszon_muszaki_dokumentacio_fieldmappig_v1.3.xlsx";

    public const string HibakodKatalogus = "ASP2_DWH_Hibakodok_es_uzenetek_v4.1.xlsx";

    private const string Szakrendszer = "iparker";

    private static readonly Lazy<IReadOnlyList<SpecAllomany>> _allomanyok = new(BetoltAllomanyok);

    private static readonly Lazy<IReadOnlyDictionary<string, string>> _fieldMappingek = new(BetoltFieldMappingek);

    /// <summary>Az IPARKER összes állománya (minden adatkör, a napló is).</summary>
    public static IReadOnlyList<SpecAllomany> Allomanyok => _allomanyok.Value;

    /// <summary>A fieldMapping v1.3 „De-perszonhoz” oszlopa, kulcs: <c>adatkör/állomány</c>.</summary>
    public static IReadOnlyDictionary<string, string> FieldMappingek => _fieldMappingek.Value;

    /// <summary>
    /// A hibakód-katalógus v4.1 kóddal rendelkező sorai: (program, kód, típus: <c>T</c> technikai / <c>F</c> felhasználói).
    /// A kód nélküli (<c>DWHFileService</c>) és a kód nélkül felsorolt sorok kimaradnak. A típus üres, ha a katalógus
    /// sora hiányos (a <c>takaritas.sh</c> 40-es sorában a „T” a leírás oszlopába csúszott).
    /// </summary>
    public static IReadOnlyList<(string Program, int Kod, string Tipus)> Hibakodok()
    {
        var sorok = XlsxOlvaso.Lap(Utvonal(HibakodKatalogus), "Hibakódok");

        FejlecEllenoriz(sorok, new Dictionary<string, string>
        {
            ["A"] = "Program",
            ["B"] = "Hibakód",
        });

        return sorok
            .Skip(1)
            .Where(s => int.TryParse(s.GetValueOrDefault("B"), System.Globalization.CultureInfo.InvariantCulture, out _))
            .Select(s => (s["A"], int.Parse(s["B"], System.Globalization.CultureInfo.InvariantCulture), s.GetValueOrDefault("E", string.Empty).Trim()))
            .ToList();
    }

    private static string Utvonal(string fajl) => Path.Combine(AppContext.BaseDirectory, "spec", fajl);

    private static List<SpecAllomany> BetoltAllomanyok()
    {
        var sorok = XlsxOlvaso.Lap(Utvonal(UzletiMelleklet), "Állományok");

        // Ha a spec szerkezete változik, ne csendben olvassunk rossz oszlopot.
        FejlecEllenoriz(sorok, new Dictionary<string, string>
        {
            ["A"] = "Szakrendszer azonosító",
            ["B"] = "Adatkör azonosító",
            ["C"] = "Állomány azonosító",
            ["F"] = "Oszlop",
            ["H"] = "Adattípus",
            ["K"] = "Elsődleges kulcs",
            ["N"] = "Formátum",
            ["S"] = "Deperszon.\neljárás",
        });

        return sorok
            .Where(s => s.GetValueOrDefault("A") == Szakrendszer)
            .GroupBy(s => (Adatkor: s["B"], Allomany: s["C"]))
            .Select(g => new SpecAllomany(
                g.Key.Adatkor,
                g.Key.Allomany,
                g.Select(s => new SpecOszlop(
                        s["F"],
                        s["H"],
                        s.GetValueOrDefault("N"),
                        s.GetValueOrDefault("K") == "Igen",
                        s.GetValueOrDefault("S")))
                    .ToList()))
            .ToList();
    }

    private static Dictionary<string, string> BetoltFieldMappingek()
    {
        var sorok = XlsxOlvaso.Lap(Utvonal(FieldMappingDokumentum), "FieldMapping");

        FejlecEllenoriz(sorok, new Dictionary<string, string>
        {
            ["A"] = "Szakrendszer azonosító",
            ["B"] = "Adatkör azonosító",
            ["C"] = "Állomány azonosító",
            ["D"] = "De-perszonhoz fieldMapping",
        });

        return sorok
            .Where(s => s.GetValueOrDefault("A") == Szakrendszer)
            .ToDictionary(s => s["B"] + "/" + s["C"], s => s["D"], StringComparer.Ordinal);
    }

    private static void FejlecEllenoriz(IReadOnlyList<IReadOnlyDictionary<string, string>> sorok, Dictionary<string, string> elvart)
    {
        var fejlec = sorok.FirstOrDefault(s => s.GetValueOrDefault("A") == elvart["A"])
            ?? throw new InvalidOperationException("A spec-dokumentum fejlécsora nem található.");

        foreach (var (oszlop, cim) in elvart)
        {
            if (fejlec.GetValueOrDefault(oszlop) != cim)
            {
                throw new InvalidOperationException(
                    $"A spec-dokumentum {oszlop} oszlopa nem „{cim}”, hanem „{fejlec.GetValueOrDefault(oszlop)}”.");
            }
        }
    }
}

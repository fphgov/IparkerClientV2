using System.IO.Compression;
using System.Xml.Linq;

namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>
/// Minimális xlsx-olvasó a spec-dokumentumokhoz: egy lap celláinak szöveges értéke, képlet és
/// formázás nélkül (új csomag helyett, döntés 2026-12-22, T-1.1).
/// </summary>
internal static class XlsxOlvaso
{
    private static readonly XNamespace _fo = "http://schemas.openxmlformats.org/spreadsheetml/2006/main";
    private static readonly XNamespace _rel = "http://schemas.openxmlformats.org/officeDocument/2006/relationships";
    private static readonly XNamespace _csomagRel = "http://schemas.openxmlformats.org/package/2006/relationships";

    /// <summary>
    /// A lap nem üres sorai sorrendben; soronként oszlopbetű → cellaérték (az üres cellák nélkül).
    /// </summary>
    public static IReadOnlyList<IReadOnlyDictionary<string, string>> Lap(string fajl, string lapNev)
    {
        using var zip = ZipFile.OpenRead(fajl);
        var megosztott = MegosztottSzovegek(zip);
        var lap = Betolt(zip, LapUtvonal(zip, lapNev));

        return lap.Descendants(_fo + "row")
            .Select(sor => (IReadOnlyDictionary<string, string>)sor.Elements(_fo + "c")
                .Select(cella => (Oszlop: OszlopBetu(cella), Ertek: Ertek(cella, megosztott)))
                .Where(c => c.Ertek.Length > 0)
                .ToDictionary(c => c.Oszlop, c => c.Ertek, StringComparer.Ordinal))
            .Where(sor => sor.Count > 0)
            .ToList();
    }

    private static string LapUtvonal(ZipArchive zip, string lapNev)
    {
        var munkafuzet = Betolt(zip, "xl/workbook.xml");
        var lap = munkafuzet.Descendants(_fo + "sheet").FirstOrDefault(s => (string?)s.Attribute("name") == lapNev)
            ?? throw new InvalidOperationException($"Nincs ilyen lap: '{lapNev}'.");
        var relId = (string?)lap.Attribute(_rel + "id");

        var cel = Betolt(zip, "xl/_rels/workbook.xml.rels")
            .Descendants(_csomagRel + "Relationship")
            .Where(r => (string?)r.Attribute("Id") == relId)
            .Select(r => (string?)r.Attribute("Target"))
            .FirstOrDefault()
            ?? throw new InvalidOperationException($"A(z) '{lapNev}' lap kapcsolata hiányzik.");

        return cel.StartsWith('/') ? cel.TrimStart('/') : "xl/" + cel;
    }

    private static List<string> MegosztottSzovegek(ZipArchive zip) =>
        zip.GetEntry("xl/sharedStrings.xml") is null
            ? []
            : Betolt(zip, "xl/sharedStrings.xml")
                .Root!
                .Elements(_fo + "si")
                .Select(Szoveg)
                .ToList();

    private static string Ertek(XElement cella, List<string> megosztott)
    {
        var v = (string?)cella.Element(_fo + "v");

        return (string?)cella.Attribute("t") switch
        {
            "s" when v is not null => megosztott[int.Parse(v, System.Globalization.CultureInfo.InvariantCulture)],
            "inlineStr" => Szoveg(cella.Element(_fo + "is")!),
            _ => v ?? string.Empty,
        };
    }

    // Formázott (rich text) szövegnél több <t> elem van; a fonetikus (rPh) rész nem tartozik az értékhez.
    private static string Szoveg(XElement elem) =>
        string.Concat(elem.Descendants(_fo + "t")
            .Where(t => t.Parent?.Name != _fo + "rPh")
            .Select(t => t.Value));

    private static string OszlopBetu(XElement cella) =>
        new(((string?)cella.Attribute("r") ?? string.Empty).TakeWhile(char.IsAsciiLetterUpper).ToArray());

    private static XDocument Betolt(ZipArchive zip, string utvonal)
    {
        var bejegyzes = zip.GetEntry(utvonal) ?? throw new InvalidOperationException($"Hiányzó xlsx-rész: '{utvonal}'.");
        using var adat = bejegyzes.Open();

        return XDocument.Load(adat);
    }
}

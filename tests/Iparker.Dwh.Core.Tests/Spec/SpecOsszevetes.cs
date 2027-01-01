using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>
/// Az adatkör-leírók összevetése az üzleti melléklettel és a fieldMapping dokumentummal (15.2, BR-02):
/// állományok, oszlopnevek, sorrend, adattípus és formátum, elsődleges kulcs, deperszonalizálás.
/// Tiszta függvény: az eltérések listáját adja, a kivételeket a hívó szűri.
/// </summary>
internal static class SpecOsszevetes
{
    public static IReadOnlyList<SpecElteres> Osszevet(
        IReadOnlyList<AdatkorLeiro> leirok,
        IReadOnlyList<SpecAllomany> spec,
        IReadOnlyDictionary<string, string> fieldMappingek)
    {
        var elteresek = new List<SpecElteres>();

        foreach (var adatkor in leirok)
        {
            var specAllomanyok = spec.Where(a => a.Adatkor == adatkor.Kod).ToList();

            foreach (var specAllomany in specAllomanyok)
            {
                if (specAllomany.Nev == NaploLeiro.Nev)
                {
                    var naplo = NaploLeiro.Oszlopok.Select(o => (o.Nev, o.Tipus, Pk: false, Deperszon: (string?)null)).ToList();
                    OszlopokOsszevet(adatkor.Kod, NaploLeiro.Nev, naplo, specAllomany.Oszlopok, elteresek);
                    continue;
                }

                var leiro = adatkor.Allomanyok.FirstOrDefault(a => a.Nev == specAllomany.Nev);
                if (leiro is null)
                {
                    elteresek.Add(new(adatkor.Kod, specAllomany.Nev, null, ElteresFajta.HianyzoAllomany, "a specben szerepel, leírója nincs"));
                    continue;
                }

                var oszlopok = leiro.Oszlopok.Select(o => (o.Nev, o.Tipus, Pk: o.ElsodlegesKulcs, Deperszon: o.DeperszonEljaras)).ToList();
                OszlopokOsszevet(adatkor.Kod, leiro.Nev, oszlopok, specAllomany.Oszlopok, elteresek);
                FieldMappingOsszevet(
                    adatkor.Kod,
                    leiro,
                    fieldMappingek.GetValueOrDefault(adatkor.Kod + "/" + leiro.Nev, string.Empty),
                    elteresek);
            }

            var specNevek = specAllomanyok.Select(a => a.Nev).ToHashSet(StringComparer.Ordinal);
            foreach (var nev in adatkor.Allomanyok.Select(a => a.Nev).Append(NaploLeiro.Nev).Where(n => !specNevek.Contains(n)))
            {
                elteresek.Add(new(adatkor.Kod, nev, null, ElteresFajta.TobbletAllomany, "a leíróban szerepel, a specben nincs"));
            }
        }

        return elteresek;
    }

    /// <summary>Az üzleti melléklet adattípusa és formátuma a modell típusára képezve; ismeretlennél <c>null</c>.</summary>
    public static DwhTipus? SpecTipus(string adattipus, string? formatum) => (adattipus, formatum) switch
    {
        ("Azonosító", null) => DwhTipus.Azonosito,
        ("Karakteres", null) => DwhTipus.Karakteres,
        ("Karakteres", "HH24:MM") => DwhTipus.Ido,
        ("Dátum", "YYYY-MM-DD") => DwhTipus.Datum,
        ("Dátum", "YYYY") => DwhTipus.Ev,
        ("Boolean", null) => DwhTipus.Logikai,
        ("Numerikus", null) => DwhTipus.Numerikus,
        _ => null,
    };

    private static void OszlopokOsszevet(
        string adatkor,
        string allomany,
        List<(string Nev, DwhTipus Tipus, bool Pk, string? Deperszon)> leiro,
        IReadOnlyList<SpecOszlop> spec,
        List<SpecElteres> elteresek)
    {
        var leiroNevek = leiro.Select(o => o.Nev).ToList();
        var specNevek = spec.Select(o => o.Nev).ToList();

        foreach (var nev in specNevek.Except(leiroNevek, StringComparer.Ordinal))
        {
            elteresek.Add(new(adatkor, allomany, nev, ElteresFajta.HianyzoOszlop, "a specben szerepel, a leíróban nincs"));
        }

        foreach (var nev in leiroNevek.Except(specNevek, StringComparer.Ordinal))
        {
            elteresek.Add(new(adatkor, allomany, nev, ElteresFajta.TobbletOszlop, "a leíróban szerepel, a specben nincs"));
        }

        var kozosLeiro = leiroNevek.Where(specNevek.Contains).ToList();
        var kozosSpec = specNevek.Where(leiroNevek.Contains).ToList();
        if (!kozosLeiro.SequenceEqual(kozosSpec, StringComparer.Ordinal))
        {
            elteresek.Add(new(
                adatkor,
                allomany,
                null,
                ElteresFajta.Sorrend,
                $"leíró: {string.Join('|', kozosLeiro)}; spec: {string.Join('|', kozosSpec)}"));
        }

        foreach (var s in spec)
        {
            var l = leiro.FirstOrDefault(o => o.Nev == s.Nev);
            if (l.Nev is null)
            {
                continue;
            }

            var specTipus = SpecTipus(s.Adattipus, s.Formatum);
            if (specTipus != l.Tipus)
            {
                elteresek.Add(new(
                    adatkor,
                    allomany,
                    s.Nev,
                    ElteresFajta.Tipus,
                    $"leíró: {l.Tipus}; spec: {s.Adattipus} {s.Formatum} ({specTipus?.ToString() ?? "ismeretlen"})"));
            }

            if (s.ElsodlegesKulcs != l.Pk)
            {
                elteresek.Add(new(adatkor, allomany, s.Nev, ElteresFajta.ElsodlegesKulcs, $"leíró: {l.Pk}; spec: {s.ElsodlegesKulcs}"));
            }

            if (!EljarasEgyezik(l.Deperszon, s.Deperszon))
            {
                elteresek.Add(new(
                    adatkor,
                    allomany,
                    s.Nev,
                    ElteresFajta.Deperszon,
                    $"leíró: {l.Deperszon ?? "nincs"}; spec: {s.Deperszon ?? "nincs"}"));
            }
        }
    }

    private static void FieldMappingOsszevet(string adatkor, AllomanyLeiro leiro, string specMapping, List<SpecElteres> elteresek)
    {
        var leiroLista = Felbont(leiro.FieldMapping);
        var specLista = Felbont(specMapping);
        var volt = false;

        foreach (var mezo in leiroLista.Select(m => m.Mezo).Union(specLista.Select(m => m.Mezo), StringComparer.Ordinal))
        {
            var l = leiroLista.FirstOrDefault(m => m.Mezo == mezo).Eljaras;
            var s = specLista.FirstOrDefault(m => m.Mezo == mezo).Eljaras;
            if (!EljarasEgyezik(l, s))
            {
                elteresek.Add(new(adatkor, leiro.Nev, mezo, ElteresFajta.FieldMapping, $"leíró: {l ?? "nincs"}; v1.3: {s ?? "nincs"}"));
                volt = true;
            }
        }

        if (!volt && !leiroLista.Select(m => m.Mezo).SequenceEqual(specLista.Select(m => m.Mezo), StringComparer.Ordinal))
        {
            elteresek.Add(new(
                adatkor,
                leiro.Nev,
                null,
                ElteresFajta.FieldMapping,
                $"sorrend; leíró: {leiro.FieldMapping}; v1.3: {specMapping}"));
        }
    }

    private static List<(string Mezo, string? Eljaras)> Felbont(string mapping) =>
        mapping.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(elem => elem.Split('|', StringSplitOptions.TrimEntries))
            .Select(r => (r[0], (string?)(r.Length > 1 ? r[1] : string.Empty)))
            .ToList();

    // A v1.3 és az xlsx más-más alakot használ (Egyeb/egyeb, Adoazonosito_CDV/adoazon_cdv); BR-04.
    private static bool EljarasEgyezik(string? a, string? b) =>
        string.Equals(Egysegesit(a), Egysegesit(b), StringComparison.OrdinalIgnoreCase);

    private static string? Egysegesit(string? eljaras)
    {
        if (string.IsNullOrWhiteSpace(eljaras))
        {
            return null;
        }

        return string.Equals(eljaras.Trim(), "adoazon_cdv", StringComparison.OrdinalIgnoreCase)
            ? DeperszonEljarasok.AdoazonositoCdv
            : eljaras.Trim();
    }
}

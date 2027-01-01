using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Tests.Spec;

namespace Iparker.Dwh.Core.Tests.Adatkorok;

/// <summary>Spec-megfelelőség (15.2, BR-02, BR-04, NFR-40).</summary>
public sealed class SpecMegfelelosegTests
{
    [Fact]
    public void BR02_a_leirok_megfelelnek_a_spec_dokumentumoknak_a_kivetelekkel()
    {
        var elteresek = Osszevet(AdatkorLeirok.Osszes);

        var nemVart = elteresek.Where(e => !SpecKivetelek.Lista.Any(k => k.Fedi(e))).Select(e => e.ToString()).ToList();

        Assert.Empty(nemVart);
    }

    [Fact]
    public void BR02_minden_kiveteltetel_meg_szukseges()
    {
        var elteresek = Osszevet(AdatkorLeirok.Osszes);

        var felesleges = SpecKivetelek.Lista.Where(k => !elteresek.Any(k.Fedi)).ToList();

        Assert.Empty(felesleges);
    }

    [Fact]
    public void BR02_a_spec_beolvasasa_mind_a_19_allomanyt_es_a_naplokat_adja()
    {
        var allomanyok = SpecDokumentumok.Allomanyok.Where(a => a.Adatkor is "szallas" or "uzlet").ToList();

        Assert.Equal(21, allomanyok.Count);
        Assert.Equal(43, allomanyok.Single(a => a is { Adatkor: "szallas", Nev: "szhely" }).Oszlopok.Count);
        Assert.Equal(55, allomanyok.Single(a => a is { Adatkor: "uzlet", Nev: "uzlet" }).Oszlopok.Count);
        Assert.Equal(
            "uzem_nev|egyeb,adoszam|adoazonosito_cdv,kozter_nev|egyeb,kozter_jell|egyeb,hazszam|egyeb,cim_kieg|egyeb,egyeb_uzem_azon|egyeb",
            SpecDokumentumok.FieldMappingek["uzlet/uzem"]);
    }

    [Fact]
    public void BR02_elhagyott_oszlop_elteres()
    {
        var leiro = Modosit("szhely", o => [.. o.Where(x => x.Nev != "irsz")]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "szhely", Oszlop: "irsz", Fajta: ElteresFajta.HianyzoOszlop });
    }

    [Fact]
    public void BR02_tobblet_oszlop_elteres()
    {
        var leiro = Modosit("forg", o => [.. o, OszlopLeiro.Ures("uj_oszlop", DwhTipus.Azonosito)]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "forg", Oszlop: "uj_oszlop", Fajta: ElteresFajta.TobbletOszlop });
    }

    [Fact]
    public void BR02_felcserelt_sorrend_elteres()
    {
        var leiro = Modosit("forg", o => [o[1], o[0], .. o.Skip(2)]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "forg", Fajta: ElteresFajta.Sorrend });
    }

    [Fact]
    public void BR02_rossz_tipus_elteres()
    {
        var leiro = Modosit("forg", o => [.. o.Select(x => x.Nev == "ev" ? x with { Tipus = DwhTipus.Datum } : x)]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "forg", Oszlop: "ev", Fajta: ElteresFajta.Tipus });
    }

    [Fact]
    public void BR02_rossz_elsodleges_kulcs_elteres()
    {
        var leiro = Modosit("szhely", o => [.. o.Select(x => x.Nev == "szhely_azon" ? x with { ElsodlegesKulcs = false } : x)]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "szhely", Oszlop: "szhely_azon", Fajta: ElteresFajta.ElsodlegesKulcs });
    }

    [Fact]
    public void BR04_hianyzo_deperszonalizalas_elteres_a_mellekletben_es_a_fieldMappingben()
    {
        var leiro = Modosit("szhely", o => [.. o.Select(x => x.Nev == "szhely_nev" ? x with { DeperszonEljaras = null } : x)]);

        var elteresek = Osszevet([leiro]);

        Assert.Contains(elteresek, e => e is { Allomany: "szhely", Oszlop: "szhely_nev", Fajta: ElteresFajta.Deperszon });
        Assert.Contains(elteresek, e => e is { Allomany: "szhely", Oszlop: "szhely_nev", Fajta: ElteresFajta.FieldMapping });
    }

    [Fact]
    public void BR04_rossz_eljarasnev_elteres()
    {
        // A régi kliens bevásárlóközpont-hibája (R-22): „v” az „egyeb” helyett.
        var leiro = Modosit("szhely", o => [.. o.Select(x => x.Nev == "kozter_nev" ? x with { DeperszonEljaras = "v" } : x)]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "szhely", Oszlop: "kozter_nev", Fajta: ElteresFajta.FieldMapping });
    }

    [Fact]
    public void BR02_hianyzo_allomany_elteres()
    {
        var szallas = AdatkorLeirok.Szallas;
        var leiro = new AdatkorLeiro(szallas.Kod, szallas.AdatkorId, [.. szallas.Allomanyok.Where(a => a.Nev != "forg")]);

        Assert.Contains(Osszevet([leiro]), e => e is { Allomany: "forg", Fajta: ElteresFajta.HianyzoAllomany });
    }

    [Theory]
    [InlineData("Azonosító", null, DwhTipus.Azonosito)]
    [InlineData("Karakteres", null, DwhTipus.Karakteres)]
    [InlineData("Karakteres", "HH24:MM", DwhTipus.Ido)]
    [InlineData("Dátum", "YYYY-MM-DD", DwhTipus.Datum)]
    [InlineData("Dátum", "YYYY", DwhTipus.Ev)]
    [InlineData("Boolean", null, DwhTipus.Logikai)]
    [InlineData("Numerikus", null, DwhTipus.Numerikus)]
    public void Spec_tipus_lekepezese(string adattipus, string? formatum, DwhTipus elvart)
    {
        Assert.Equal(elvart, SpecOsszevetes.SpecTipus(adattipus, formatum));
    }

    [Fact]
    public void Ismeretlen_spec_tipus_null()
    {
        Assert.Null(SpecOsszevetes.SpecTipus("Dátum", "DD.MM.YYYY"));
    }

    private static IReadOnlyList<SpecElteres> Osszevet(IReadOnlyList<AdatkorLeiro> leirok) =>
        SpecOsszevetes.Osszevet(leirok, SpecDokumentumok.Allomanyok, SpecDokumentumok.FieldMappingek);

    // A szállás adatkör egy állományának saját oszlopait (az első öt utániakat) módosítja.
    private static AdatkorLeiro Modosit(string allomany, Func<IReadOnlyList<OszlopLeiro>, IReadOnlyList<OszlopLeiro>> modositas)
    {
        var szallas = AdatkorLeirok.Szallas;

        return new AdatkorLeiro(
            szallas.Kod,
            szallas.AdatkorId,
            [
                .. szallas.Allomanyok.Select(a => a.Nev != allomany
                    ? a
                    : new AllomanyLeiro(a.Nev, a.Forras, modositas([.. a.Oszlopok.Skip(AllomanyLeiro.FejreszOszlopok.Count)]))),
            ]);
    }
}

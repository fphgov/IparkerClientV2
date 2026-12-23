using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>A csomagbeli napló és az állományok alapneve (BR-06, BR-09, BR-23).</summary>
public sealed class NaploFormazoTests
{
    private static readonly DateOnly _tol = new(2026, 12, 12);
    private static readonly DateOnly _ig = new(2026, 12, 22);

    // A régi kliens naplósorrendje szó szerint (Package.cs, UzletPackage.cs: CreateFileAndCompressIt).
    private static readonly string[] _regiSzallasSorrend =
        ["esemeny", "forg", "szhely", "uzem", "ntakellenorzes"];

    private static readonly string[] _regiUzletSorrend =
    [
        "bevasarlokp", "uzlet", "uzlettermek", "uzem", "tulajdonos", "esemeny", "nyitvatartas",
        "szutrend", "szakhathoz", "kulonengedely", "uzletkertevjell", "uzltermkertevjell",
        "uzletkertevform", "uzltermkertevform",
    ];

    public static TheoryData<string> AdatkorKodok => ["szallas", "uzlet"];

    [Fact]
    public void BR06_alapnev_iparker_adatkor_pir_allomany_pir_tol_ig()
    {
        var fejresz = new FejreszErtekek("szallas", _tol, _ig);

        Assert.Equal("iparker_szallas_735638_szhely_735638_20261212_20261222", AllomanyNev.Alapnev(fejresz, "szhely"));
        Assert.Equal("iparker_szallas_735638_naplo_735638_20261212_20261222", AllomanyNev.Alapnev(fejresz, NaploLeiro.Nev));
    }

    [Fact]
    public void BR06_alapnev_egynapos_idoszakkal_es_evhatarral()
    {
        Assert.Equal(
            "iparker_uzlet_735638_uzem_735638_20261231_20261231",
            AllomanyNev.Alapnev(new FejreszErtekek("uzlet", new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31)), "uzem"));
        Assert.Equal(
            "iparker_uzlet_735638_uzem_735638_20261231_20270101",
            AllomanyNev.Alapnev(new FejreszErtekek("uzlet", new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 1)), "uzem"));
    }

    [Fact]
    public void BR09_szallas_sorrend_a_regi_kliens_szerint()
    {
        Assert.Equal(_regiSzallasSorrend, NaploAllomanyai(AdatkorLeirok.Szallas));
    }

    [Fact]
    public void BR09_uzlet_sorrend_a_regi_kliens_szerint()
    {
        Assert.Equal(_regiUzletSorrend, NaploAllomanyai(AdatkorLeirok.Uzlet));
    }

    [Fact]
    public void BR09_sor_formatuma_fejlec_es_zaro_sorveg_nelkul()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var fejresz = new FejreszErtekek(adatkor.Kod, _tol, _ig);
        var allomanyok = adatkor.Allomanyok
            .Select((a, i) => (a.Nev, Allomany: new FormazottAllomany("fejlec", i * 10)))
            .ToDictionary(x => x.Nev, x => x.Allomany, StringComparer.Ordinal);

        var naplo = NaploFormazo.Naplo(adatkor, fejresz, allomanyok);

        Assert.Equal(
            "iparker_szallas_735638_esemeny_735638_20261212_20261222|2026-12-12|2026-12-22|0\n"
            + "iparker_szallas_735638_forg_735638_20261212_20261222|2026-12-12|2026-12-22|10\n"
            + "iparker_szallas_735638_szhely_735638_20261212_20261222|2026-12-12|2026-12-22|20\n"
            + "iparker_szallas_735638_uzem_735638_20261212_20261222|2026-12-12|2026-12-22|30\n"
            + "iparker_szallas_735638_ntakellenorzes_735638_20261212_20261222|2026-12-12|2026-12-22|40",
            naplo);
    }

    [Theory]
    [MemberData(nameof(AdatkorKodok))]
    public void BR09_minden_dat_allomanyhoz_pontosan_egy_sor_negy_mezovel(string kod)
    {
        var adatkor = Adatkor(kod);
        var fejresz = new FejreszErtekek(kod, _tol, _ig);

        var sorok = NaploFormazo.Naplo(adatkor, fejresz, Allomanyok(adatkor, 3)).Split('\n');

        Assert.Equal(adatkor.Allomanyok.Count, sorok.Length);
        Assert.All(sorok, sor => Assert.Equal(NaploLeiro.Oszlopok.Count, sor.Split('|').Length));
        Assert.Equal(
            adatkor.Allomanyok.Select(a => AllomanyNev.Alapnev(fejresz, a.Nev)),
            sorok.Select(s => s.Split('|')[0]));
        Assert.DoesNotContain(sorok, s => s.Contains(".dat", StringComparison.Ordinal));
    }

    [Fact]
    public void BR23_ures_allomany_csak_fejlec_es_a_naploban_0()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var fejresz = new FejreszErtekek(adatkor.Kod, _tol, _ig);
        var ures = SorFormazo.Allomany(adatkor.Allomany("forg"), fejresz, []);
        var allomanyok = Allomanyok(adatkor, 5);
        allomanyok["forg"] = ures;

        var naplo = NaploFormazo.Naplo(adatkor, fejresz, allomanyok);

        Assert.Equal(SorFormazo.Fejlec(adatkor.Allomany("forg")), ures.Tartalom);
        Assert.Equal(0, ures.SorDb);
        Assert.Contains("iparker_szallas_735638_forg_735638_20261212_20261222|2026-12-12|2026-12-22|0", naplo.Split('\n'));
    }

    [Fact]
    public void BR09_hianyzo_allomany_hibat_dob()
    {
        var adatkor = AdatkorLeirok.Uzlet;
        var allomanyok = Allomanyok(adatkor, 1);
        allomanyok.Remove("szutrend");

        var hiba = Assert.Throws<ArgumentException>(
            () => NaploFormazo.Naplo(adatkor, new FejreszErtekek(adatkor.Kod, _tol, _ig), allomanyok));

        Assert.Contains("szutrend", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR09_ismeretlen_allomany_hibat_dob()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var allomanyok = Allomanyok(adatkor, 1);
        allomanyok["bevasarlokp"] = new FormazottAllomany("fejlec", 0);

        var hiba = Assert.Throws<ArgumentException>(
            () => NaploFormazo.Naplo(adatkor, new FejreszErtekek(adatkor.Kod, _tol, _ig), allomanyok));

        Assert.Contains("bevasarlokp", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR09_eltero_adatkorkod_hibat_dob()
    {
        var adatkor = AdatkorLeirok.Szallas;

        Assert.Throws<ArgumentException>(
            () => NaploFormazo.Naplo(adatkor, new FejreszErtekek("uzlet", _tol, _ig), Allomanyok(adatkor, 1)));
    }

    private static AdatkorLeiro Adatkor(string kod) => AdatkorLeirok.Osszes.Single(a => a.Kod == kod);

    private static Dictionary<string, FormazottAllomany> Allomanyok(AdatkorLeiro adatkor, int sorDb) =>
        adatkor.Allomanyok.ToDictionary(a => a.Nev, _ => new FormazottAllomany("fejlec", sorDb), StringComparer.Ordinal);

    private static string[] NaploAllomanyai(AdatkorLeiro adatkor)
    {
        var fejresz = new FejreszErtekek(adatkor.Kod, _tol, _ig);
        var elotag = $"iparker_{adatkor.Kod}_735638_";
        var utotag = "_735638_20261212_20261222";

        return
        [
            .. NaploFormazo.Naplo(adatkor, fejresz, Allomanyok(adatkor, 1))
                .Split('\n')
                .Select(sor => sor.Split('|')[0])
                .Select(nev => nev[elotag.Length..^utotag.Length]),
        ];
    }
}

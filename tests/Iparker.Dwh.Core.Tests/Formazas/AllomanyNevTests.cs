using System.Text.RegularExpressions;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>Az állományok neve (BR-06, BR-06a). Az alapnév tesztjei a <see cref="NaploFormazoTests"/>-ben.</summary>
public sealed partial class AllomanyNevTests
{
    private static readonly DateOnly _tol = new(2026, 12, 12);
    private static readonly DateOnly _ig = new(2026, 12, 22);

    public static TheoryData<string> AdatkorKodok => ["szallas", "uzlet"];

    [Fact]
    public void BR06_dat_allomany_neve()
    {
        Assert.Equal(
            "iparker_szallas_735638_szhely_735638_20261212_20261222.dat",
            AllomanyNev.Dat(new FejreszErtekek("szallas", _tol, _ig), "szhely"));
    }

    [Fact]
    public void BR06_naplo_neve()
    {
        Assert.Equal(
            "iparker_uzlet_735638_naplo_735638_20261212_20261222.log",
            AllomanyNev.Naplo(new FejreszErtekek("uzlet", _tol, _ig)));
    }

    [Theory]
    [MemberData(nameof(AdatkorKodok))]
    public void BR06_allomanynevek_nem_kapjak_meg_a_csomagverzio_utotagjat(string adatkorKod)
    {
        // A csomagverzió csak a csomagnéven jelenik meg; az állománynevek minden verzióban azonosak.
        var adatkor = AdatkorLeirok.Osszes.Single(a => a.Kod == adatkorKod);
        var fejresz = new FejreszErtekek(adatkorKod, _tol, _ig);
        var csomag = CsomagNev.Nev(fejresz, 2);

        Assert.EndsWith("_20261222_2.tar.gz", csomag, StringComparison.Ordinal);
        foreach (var nev in AllomanyNevek(adatkor, fejresz))
        {
            Assert.EndsWith("_20261212_20261222" + Path.GetExtension(nev), nev, StringComparison.Ordinal);
        }
    }

    [Theory]
    [MemberData(nameof(AdatkorKodok))]
    public void BR06a_minden_generalt_nev_csak_kisbetut_szamjegyet_es_alahuzast_tartalmaz(string adatkorKod)
    {
        var adatkor = AdatkorLeirok.Osszes.Single(a => a.Kod == adatkorKod);
        var fejresz = new FejreszErtekek(adatkorKod, _tol, _ig);
        string[] nevek = [.. AllomanyNevek(adatkor, fejresz), CsomagNev.Nev(fejresz, 0), CsomagNev.Nev(fejresz, 10)];

        Assert.All(nevek, nev => Assert.Matches(ErvenyesFajlnev(), nev));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Szhely")]
    [InlineData("sz-hely")]
    [InlineData("szhely.dat")]
    [InlineData("száll")]
    public void BR06a_ervenytelen_allomanynev_kivetelt_dob(string allomany)
    {
        var fejresz = new FejreszErtekek("szallas", _tol, _ig);

        Assert.Throws<ArgumentException>(() => AllomanyNev.Alapnev(fejresz, allomany));
        Assert.Throws<ArgumentException>(() => AllomanyNev.Dat(fejresz, allomany));
    }

    private static IEnumerable<string> AllomanyNevek(AdatkorLeiro adatkor, FejreszErtekek fejresz) =>
        adatkor.Allomanyok.Select(a => AllomanyNev.Dat(fejresz, a.Nev)).Append(AllomanyNev.Naplo(fejresz));

    [GeneratedRegex(@"^[a-z0-9_]+(\.dat|\.log|\.tar\.gz)$")]
    private static partial Regex ErvenyesFajlnev();
}

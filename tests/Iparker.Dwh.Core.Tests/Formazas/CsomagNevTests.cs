using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>A csomag neve (BR-05, SPEC 4).</summary>
public sealed class CsomagNevTests
{
    private static readonly DateOnly _tol = new(2026, 12, 12);
    private static readonly DateOnly _ig = new(2026, 12, 22);

    [Theory]
    [InlineData("szallas", "iparker_szallas_735638_735638_20261212_20261222.tar.gz")]
    [InlineData("uzlet", "iparker_uzlet_735638_735638_20261212_20261222.tar.gz")]
    public void BR05_elso_kuldes_csomagneve_utotag_nelkul(string adatkor, string vart)
    {
        Assert.Equal(vart, CsomagNev.Nev(new FejreszErtekek(adatkor, _tol, _ig), 0));
    }

    [Theory]
    [InlineData(1, "iparker_szallas_735638_735638_20261212_20261222_1.tar.gz")]
    [InlineData(2, "iparker_szallas_735638_735638_20261212_20261222_2.tar.gz")]
    [InlineData(12, "iparker_szallas_735638_735638_20261212_20261222_12.tar.gz")]
    public void BR05_ismetelt_kuldes_csomagneve_n_utotaggal(int kuldesSorszama, string vart)
    {
        Assert.Equal(vart, CsomagNev.Nev(new FejreszErtekek("szallas", _tol, _ig), kuldesSorszama));
    }

    [Theory]
    [InlineData("szallas", 0)]
    [InlineData("szallas", 3)]
    [InlineData("uzlet", 0)]
    [InlineData("uzlet", 3)]
    public void BR05_megegyezik_a_regi_kliens_nevkepzesevel(string adatkor, int kuldesSorszama)
    {
        // A régi kliens képlete szó szerint (Package.cs:323–324, UzletPackage.cs:779–780), a Test előtag nélkül (SPEC 4).
        var fileNameBase = "iparker_" + adatkor + "_735638_735638_";
        var kuldesSorszamaSzovegesen = kuldesSorszama == 0 ? string.Empty : ("_" + kuldesSorszama);
        var regi = fileNameBase + "20261212" + "_" + "20261222" + kuldesSorszamaSzovegesen + ".tar.gz";

        Assert.Equal(regi, CsomagNev.Nev(new FejreszErtekek(adatkor, _tol, _ig), kuldesSorszama));
    }

    [Fact]
    public void BR05_egynapos_idoszak_es_evhatar()
    {
        Assert.Equal(
            "iparker_uzlet_735638_735638_20261231_20270101.tar.gz",
            CsomagNev.Nev(new FejreszErtekek("uzlet", new DateOnly(2026, 12, 31), new DateOnly(2027, 1, 1)), 0));
        Assert.Equal(
            "iparker_uzlet_735638_735638_20261231_20261231.tar.gz",
            CsomagNev.Nev(new FejreszErtekek("uzlet", new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31)), 0));
    }

    [Fact]
    public void SPEC4_nincs_test_elotag()
    {
        Assert.StartsWith("iparker_", CsomagNev.Nev(new FejreszErtekek("szallas", _tol, _ig), 0), StringComparison.Ordinal);
    }

    [Fact]
    public void BR05_negativ_sorszam_kivetelt_dob()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CsomagNev.Nev(new FejreszErtekek("szallas", _tol, _ig), -1));
    }
}

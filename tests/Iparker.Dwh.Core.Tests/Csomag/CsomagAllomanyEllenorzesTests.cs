using Iparker.Dwh.Core.Csomag;

namespace Iparker.Dwh.Core.Tests.Csomag;

/// <summary>A tar.gz-be kerülő állománylista ellenőrzése (BR-09a, BR-06a).</summary>
public sealed class CsomagAllomanyEllenorzesTests
{
    private const string Szhely = "iparker_szallas_735638_szhely_735638_20261230_20261230.dat";
    private const string Uzem = "iparker_szallas_735638_uzem_735638_20261230_20261230.dat";
    private const string Naplo = "iparker_szallas_735638_naplo_735638_20261230_20261230.log";

    [Fact]
    public void BR09a_ervenyes_lista_ordinalis_nevrendben()
    {
        var eredmeny = CsomagAllomanyEllenorzes.Ellenoriz([A(Uzem), A(Naplo), A(Szhely)]);

        Assert.Equal([Naplo, Szhely, Uzem], eredmeny.Select(a => a.Nev));
    }

    [Fact]
    public void BR09a_nincs_dat_allomany()
    {
        Assert.Throws<ArgumentException>(() => CsomagAllomanyEllenorzes.Ellenoriz([A(Naplo)]));
    }

    [Fact]
    public void BR09a_ures_lista()
    {
        Assert.Throws<ArgumentException>(() => CsomagAllomanyEllenorzes.Ellenoriz([]));
    }

    [Fact]
    public void BR09a_hianyzo_naplo()
    {
        Assert.Throws<ArgumentException>(() => CsomagAllomanyEllenorzes.Ellenoriz([A(Szhely)]));
    }

    [Fact]
    public void BR09a_ket_naplo()
    {
        Assert.Throws<ArgumentException>(
            () => CsomagAllomanyEllenorzes.Ellenoriz([A(Szhely), A(Naplo), A("masik_naplo.log")]));
    }

    [Fact]
    public void BR09a_dupla_nev()
    {
        Assert.Throws<ArgumentException>(() => CsomagAllomanyEllenorzes.Ellenoriz([A(Szhely), A(Szhely), A(Naplo)]));
    }

    [Theory]
    [InlineData("adat.txt")]
    [InlineData("adat")]
    [InlineData("adat.DAT")]
    public void BR09a_csak_dat_es_log_kiterjesztes(string nev)
    {
        Assert.Throws<ArgumentException>(() => CsomagAllomanyEllenorzes.Ellenoriz([A(Szhely), A(Naplo), A(nev)]));
    }

    [Theory]
    [InlineData("mappa/adat.dat")]
    [InlineData("mappa\\adat.dat")]
    [InlineData("../adat.dat")]
    [InlineData("Adat.dat")]
    [InlineData("adat-1.dat")]
    [InlineData("ad at.dat")]
    [InlineData(".dat")]
    public void BR06a_es_BR09a_konyvtar_nelkuli_kisbetus_nev(string nev)
    {
        Assert.Throws<ArgumentException>(() => CsomagAllomanyEllenorzes.Ellenoriz([A(nev), A(Naplo)]));
    }

    [Fact]
    public void Null_lista_es_null_elem()
    {
        Assert.Throws<ArgumentNullException>(() => CsomagAllomanyEllenorzes.Ellenoriz(null!));
        Assert.Throws<ArgumentNullException>(() => CsomagAllomanyEllenorzes.Ellenoriz([A(Szhely), null!, A(Naplo)]));
    }

    private static CsomagAllomany A(string nev) => new(nev, "x"u8.ToArray());
}

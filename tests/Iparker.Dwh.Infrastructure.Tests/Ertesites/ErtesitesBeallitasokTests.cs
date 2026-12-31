using Iparker.Dwh.Core.Ertesites;
using Iparker.Dwh.Infrastructure.Ertesites;

namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>Az értesítő beállításai (SPEC 7.4, 10): a <c>;</c>-s címlista és az ellenőrzés.</summary>
public sealed class ErtesitesBeallitasokTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ;  ; ")]
    public void A_ures_cimlista_ures(string? lista)
    {
        Assert.Empty(ErtesitesBeallitasok.Cimlista(lista));
    }

    [Fact]
    public void A_cimlista_pontosvesszovel_elvalasztva_szokozok_es_ures_elemek_nelkul()
    {
        Assert.Equal(["a@pelda.test", "b@pelda.test"], ErtesitesBeallitasok.Cimlista(" a@pelda.test ;; b@pelda.test;"));
    }

    [Fact]
    public void Ervenyes_beallitasok()
    {
        var b = new ErtesitesBeallitasok(" relay.pelda.test ", ErtesitesBeallitasok.AlapPort, "iparker@pelda.test", ["u@pelda.test"], []);

        Assert.Equal("relay.pelda.test", b.Host);
        Assert.Equal(25, b.Port);
        Assert.Equal("iparker@pelda.test", b.Felado);
        Assert.Equal(["u@pelda.test"], b.Uzemelteto);
        Assert.Empty(b.Szakrendszergazda);
    }

    [Theory]
    [InlineData("nem-cim")]
    [InlineData("Nev <u@pelda.test>")]
    [InlineData("")]
    public void Ervenytelen_cimzett_cimnel_hiba_a_cim_kozlese_nelkul(string cim)
    {
        var hiba = Assert.Throws<ArgumentException>(() => new ErtesitesBeallitasok("relay", 25, "iparker@pelda.test", [cim], []));

        Assert.Equal("uzemelteto", hiba.ParamName);
        if (cim.Length > 0)
        {
            Assert.DoesNotContain(cim, hiba.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Ervenytelen_felado_hiba()
    {
        Assert.Throws<ArgumentException>(() => new ErtesitesBeallitasok("relay", 25, "rossz", [], []));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(65536)]
    public void A_port_tartomanyon_kivul_hiba(int port)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ErtesitesBeallitasok("relay", port, "iparker@pelda.test", [], []));
    }

    [Fact]
    public void Ures_host_hiba()
    {
        Assert.Throws<ArgumentException>(() => new ErtesitesBeallitasok(" ", 25, "iparker@pelda.test", [], []));
    }

    [Fact]
    public void A_csoportok_cimei_ismetles_nelkul_sorrendben()
    {
        var b = new ErtesitesBeallitasok("relay", 25, "iparker@pelda.test", ["u@pelda.test", "k@pelda.test"], ["K@pelda.test", "s@pelda.test"]);

        Assert.Equal(["u@pelda.test", "k@pelda.test", "s@pelda.test"], b.Cimek([ErtesitesCimzett.Uzemelteto, ErtesitesCimzett.Szakrendszergazda]));
        Assert.Throws<ArgumentOutOfRangeException>(() => b.Cimek([(ErtesitesCimzett)99]));
    }
}

using Iparker.Dwh.Core.Ertesites;

namespace Iparker.Dwh.Core.Tests.Ertesites;

/// <summary>Az értesítő levél és az eredmény (SPEC 5.4, NFR-23).</summary>
public sealed class ErtesitesUzenetTests
{
    [Fact]
    public void A_csoportok_ismetles_nelkul_rendezve()
    {
        var uzenet = new ErtesitesUzenet(
            "Tárgy",
            "Szöveg",
            [ErtesitesCimzett.Szakrendszergazda, ErtesitesCimzett.Uzemelteto, ErtesitesCimzett.Szakrendszergazda]);

        Assert.Equal([ErtesitesCimzett.Uzemelteto, ErtesitesCimzett.Szakrendszergazda], uzenet.Cimzettek);
        Assert.Equal("Tárgy", uzenet.Targy);
        Assert.Equal("Szöveg", uzenet.Szoveg);
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("két\nsor")]
    [InlineData("két\rsor")]
    public void Ervenytelen_targy_hiba(string targy)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ErtesitesUzenet(targy, "x", [ErtesitesCimzett.Uzemelteto]));
    }

    [Fact]
    public void Cimzettcsoport_nelkul_hiba()
    {
        Assert.Throws<ArgumentException>(() => new ErtesitesUzenet("t", "x", []));
    }

    [Fact]
    public void Ismeretlen_cimzettcsoport_hiba()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ErtesitesUzenet("t", "x", [(ErtesitesCimzett)99]));
    }

    [Fact]
    public void NFR23_a_sikertelen_eredmeny_okot_kap()
    {
        Assert.Equal(new ErtesitesEredmeny(ErtesitesKimenet.Sikertelen, "ok"), ErtesitesEredmeny.Sikertelen("ok"));
        Assert.Throws<ArgumentException>(() => ErtesitesEredmeny.Sikertelen(" "));
        Assert.Null(ErtesitesEredmeny.Elkuldve.Ok);
        Assert.Equal(ErtesitesKimenet.NincsCimzett, ErtesitesEredmeny.NincsCimzett.Kimenet);
    }
}

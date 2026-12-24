using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Tests.Idoszak;

/// <summary>
/// Az időszak-szabály (BR-10 – BR-13, BR-15, R-18).
/// </summary>
public sealed class IdoszakSzabalyTests
{
    private static DateOnly Tegnap => new(2026, 12, 23);

    [Fact]
    public void BR10_naprakesz_lanc_eseten_a_kovetkezo_nap_egynapos_idoszak()
    {
        // Az előző napi küldés tegnapelőttig ment: ma a tegnapi nap a teendő.
        var eredmeny = IdoszakSzabaly.Szamol(new DateOnly(2026, 12, 22), Tegnap);

        var kuldendo = Assert.IsType<IdoszakEredmeny.Kuldendo>(eredmeny);
        Assert.Equal(new KuldesiIdoszak(Tegnap, Tegnap), kuldendo.Idoszak);
    }

    [Fact]
    public void BR10_R18_tol_nagyobb_mint_ig_eseten_nincs_teendo()
    {
        // Ugyanazon a napon második futás: az utolsó sikeres küldés már tegnapig ment (KuldesLog 4749).
        var eredmeny = IdoszakSzabaly.Szamol(Tegnap, Tegnap);

        var naprakesz = Assert.IsType<IdoszakEredmeny.Naprakesz>(eredmeny);
        Assert.Equal(new DateOnly(2026, 12, 24), naprakesz.KovetkezoTol);
    }

    [Fact]
    public void BR10_R18_a_tegnapnal_kesobbi_utolso_veg_is_naprakesz()
    {
        // Védekezés: ha a DB-ben a tegnapnál későbbi vég van, akkor sem keletkezik fordított időszak.
        var eredmeny = IdoszakSzabaly.Szamol(new DateOnly(2026, 12, 30), Tegnap);

        Assert.IsType<IdoszakEredmeny.Naprakesz>(eredmeny);
    }

    [Theory]
    [InlineData(2026, 12, 21, 2026, 12, 22)]
    [InlineData(2026, 12, 1, 2026, 12, 2)]
    [InlineData(2025, 12, 31, 2026, 1, 1)]
    public void BR11_BR12_hezag_eseten_az_utolso_sikeres_utan_kezd_es_tegnapig_tart(
        int vegeEv, int vegeHo, int vegeNap, int tolEv, int tolHo, int tolNap)
    {
        // Kimaradt vagy hibás napok: a pótló időszak hézag és átfedés nélkül csatlakozik az utolsó sikereshez.
        var eredmeny = IdoszakSzabaly.Szamol(new DateOnly(vegeEv, vegeHo, vegeNap), Tegnap);

        var kuldendo = Assert.IsType<IdoszakEredmeny.Kuldendo>(eredmeny);
        Assert.Equal(new DateOnly(tolEv, tolHo, tolNap), kuldendo.Idoszak.Tol);
        Assert.Equal(Tegnap, kuldendo.Idoszak.Ig);
    }

    [Fact]
    public void BR11_az_egymast_koveto_idoszakok_folytonosak()
    {
        // Három egymás utáni napi futás, mindegyik sikeres: hézag és átfedés nélküli lánc.
        DateOnly vege = new(2026, 12, 20);
        foreach (var tegnap in new[] { new DateOnly(2026, 12, 21), new DateOnly(2026, 12, 23), new DateOnly(2026, 12, 24) })
        {
            var idoszak = Assert.IsType<IdoszakEredmeny.Kuldendo>(IdoszakSzabaly.Szamol(vege, tegnap)).Idoszak;
            Assert.Equal(vege.AddDays(1), idoszak.Tol);
            vege = idoszak.Ig;
        }

        Assert.Equal(new DateOnly(2026, 12, 24), vege);
    }

    [Fact]
    public void BR12_hibas_kuldes_utan_a_hibas_idoszak_ujra_benne_van()
    {
        // 12-20-ig sikeres, a 12-21 – 12-22 küldés hibás lett: a szabály csak a sikerest nézi, így 12-21-től küld.
        var eredmeny = IdoszakSzabaly.Szamol(new DateOnly(2026, 12, 20), Tegnap);

        var kuldendo = Assert.IsType<IdoszakEredmeny.Kuldendo>(eredmeny);
        Assert.Equal(new KuldesiIdoszak(new DateOnly(2026, 12, 21), Tegnap), kuldendo.Idoszak);
    }

    [Fact]
    public void BR13_sikeres_kuldes_nelkul_nincs_kiindulopont()
    {
        Assert.IsType<IdoszakEredmeny.NincsKiindulopont>(IdoszakSzabaly.Szamol(null, Tegnap));
    }

    [Fact]
    public void BR15_az_ig_legfeljebb_a_tegnapi_nap()
    {
        Assert.True(IdoszakSzabaly.IgMegengedett(Tegnap, Tegnap));
        Assert.True(IdoszakSzabaly.IgMegengedett(Tegnap.AddDays(-30), Tegnap));
        Assert.False(IdoszakSzabaly.IgMegengedett(Tegnap.AddDays(1), Tegnap));
    }

    [Fact]
    public void R18_forditott_idoszak_nem_hozhato_letre()
    {
        var ex = Assert.Throws<ArgumentException>(() => new KuldesiIdoszak(new DateOnly(2020, 6, 4), new DateOnly(2020, 6, 3)));
        Assert.Equal("tol", ex.ParamName);
    }

    [Fact]
    public void BR10_az_egynapos_idoszak_ervenyes()
    {
        var idoszak = new KuldesiIdoszak(Tegnap, Tegnap);

        Assert.Equal(Tegnap, idoszak.Tol);
        Assert.Equal(Tegnap, idoszak.Ig);
    }
}

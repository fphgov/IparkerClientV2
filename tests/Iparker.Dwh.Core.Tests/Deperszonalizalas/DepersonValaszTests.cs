using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Tests.Deperszonalizalas;

/// <summary>A Deperson-hívás paraméterei és a válasz ellenőrzése (SPEC 7.2, BR-53d).</summary>
public sealed class DepersonValaszTests
{
    private const string Keres = "a|b|c\n1|Kiss Anna|x\n2|Nagy Béla|y";

    [Theory]
    [InlineData("szallas", "szhely", "FPH_szhely_20261231")]
    [InlineData("szallas", "uzem", "FPH_uzem_20261231")]
    [InlineData("uzlet", "tulajdonos", "FPH_tulajdonos_20261231")]
    public void A_dataSourceCode_az_allomany_neve_es_a_futas_napja_mint_a_regi_kliensben(
        string adatkor,
        string allomany,
        string vart)
    {
        var leiro = (adatkor == "szallas" ? AdatkorLeirok.Szallas : AdatkorLeirok.Uzlet).Allomany(allomany);

        Assert.Equal(vart, DepersonValasz.DataSourceCode(leiro, new DateOnly(2026, 12, 31)));
    }

    [Fact]
    public void BR53d_egyezo_fejlec_es_sorszam_eseten_a_valasz_az_eredmeny()
    {
        const string valasz = "a|b|c\n1|HASH1|x\n2|HASH2|y";

        Assert.Equal(valasz, DepersonValasz.Ellenoriz("szhely", Keres, valasz));
    }

    [Theory]
    [InlineData("a|b|c\n1|HASH1|x\n2|HASH2|y\n")]
    [InlineData("a|b|c\n1|HASH1|x\n2|HASH2|y\r\n")]
    [InlineData("\na|b|c\n1|HASH1|x\n2|HASH2|y\n\n")]
    public void BR07_a_valasz_eleji_es_zaro_sorvege_levagodik_mint_a_regi_kliensben(string valasz)
    {
        Assert.Equal("a|b|c\n1|HASH1|x\n2|HASH2|y", DepersonValasz.Ellenoriz("szhely", Keres, valasz));
    }

    [Fact]
    public void BR53d_egysoros_csak_fejlec_valasz_fejleces_keresre_ervenyes()
    {
        Assert.Equal("a|b|c", DepersonValasz.Ellenoriz("szhely", "a|b|c", "a|b|c\n"));
    }

    [Theory]
    [InlineData("A|b|c\n1|HASH1|x\n2|HASH2|y")]
    [InlineData("a|b\n1|HASH1|x\n2|HASH2|y")]
    [InlineData("1|HASH1|x\n2|HASH2|y")]
    public void BR53d_eltero_fejlecsor_hiba(string valasz)
    {
        var hiba = Assert.Throws<DepersonHibaException>(() => DepersonValasz.Ellenoriz("szhely", Keres, valasz));

        Assert.Equal(DepersonHibaOka.FejlecElteres, hiba.Oka);
        Assert.Equal(HibaJelleg.Egyeb, hiba.Jelleg);
    }

    [Theory]
    [InlineData("a|b|c\n1|HASH1|x")]
    [InlineData("a|b|c\n1|HASH1|x\n2|HASH2|y\n3|HASH3|z")]
    [InlineData("a|b|c")]
    public void BR53d_eltero_adatsorszam_hiba(string valasz)
    {
        var hiba = Assert.Throws<DepersonHibaException>(() => DepersonValasz.Ellenoriz("szhely", Keres, valasz));

        Assert.Equal(DepersonHibaOka.SorszamElteres, hiba.Oka);
        Assert.Equal("szhely", hiba.Allomany);
    }

    [Fact]
    public void BR07_belso_CR_sorveg_hiba()
    {
        var hiba = Assert.Throws<DepersonHibaException>(
            () => DepersonValasz.Ellenoriz("szhely", Keres, "a|b|c\r\n1|HASH1|x\r\n2|HASH2|y"));

        Assert.Equal(DepersonHibaOka.Sorveg, hiba.Oka);
    }

    [Theory]
    [InlineData("{\"ErrorCode\":\"E12\",\"Message\":\"Hibás formátum\"}", "E12")]
    [InlineData("{\"ErrorCode\": 3}", "3")]
    [InlineData("ErrorCode=FORMAT_ERROR", "FORMAT_ERROR")]
    [InlineData("ErrorCode", null)]
    [InlineData("<html>ErrorCode: <b>Kiss Anna</b></html>", null)]
    public void BR53d_ErrorCode_a_valaszban_hiba_es_csak_a_kod_kerul_a_kivetelbe(string valasz, string? kod)
    {
        var hiba = Assert.Throws<DepersonHibaException>(() => DepersonValasz.Ellenoriz("szhely", Keres, valasz));

        Assert.Equal(DepersonHibaOka.ErrorCode, hiba.Oka);
        Assert.Equal(kod, hiba.ErrorCode);
        Assert.Equal(HibaJelleg.Egyeb, hiba.Jelleg);
        Assert.DoesNotContain("Kiss", hiba.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Hibás formátum", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR52d_a_hibauzenet_nem_tartalmaz_mezoerteket()
    {
        var hiba = Assert.Throws<DepersonHibaException>(
            () => DepersonValasz.Ellenoriz("szhely", Keres, "a|b|c\n1|Kiss Anna|x"));

        Assert.DoesNotContain("Kiss Anna", hiba.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("Nagy Béla", hiba.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(DepersonHibaOka.Idotullepes, null, HibaJelleg.Idotullepes)]
    [InlineData(DepersonHibaOka.HalozatiHiba, null, HibaJelleg.HalozatiHiba)]
    [InlineData(DepersonHibaOka.HttpStatusz, 500, HibaJelleg.HttpStatusz)]
    [InlineData(DepersonHibaOka.HttpStatusz, 302, HibaJelleg.Egyeb)]
    [InlineData(DepersonHibaOka.ErrorCode, null, HibaJelleg.Egyeb)]
    public void BR60_a_hiba_jellege_az_ok_szerint(DepersonHibaOka oka, int? statusz, HibaJelleg vart)
    {
        var hiba = new DepersonHibaException(oka, "szhely", "hiba", httpStatusz: statusz);

        Assert.Equal(vart, hiba.Jelleg);
    }

    [Fact]
    public void A_szabvanyos_konstruktorok_ok_nelkul_egyeb_jelleguek()
    {
        var belso = new InvalidOperationException("belső");

        Assert.Equal(HibaJelleg.Egyeb, new DepersonHibaException().Jelleg);
        Assert.Equal("üzenet", new DepersonHibaException("üzenet").Message);
        Assert.Same(belso, new DepersonHibaException("üzenet", belso).InnerException);
        Assert.Null(new DepersonHibaException("üzenet").Oka);
    }

    [Fact]
    public void A_HibatJelez_a_regi_klienssel_azonosan_az_ErrorCode_szora_dont()
    {
        Assert.True(DepersonValasz.HibatJelez("x ErrorCode y"));
        Assert.False(DepersonValasz.HibatJelez("errorcode"));
    }
}

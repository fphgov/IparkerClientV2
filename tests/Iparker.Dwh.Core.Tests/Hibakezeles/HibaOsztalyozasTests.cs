using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Tests.Hibakezeles;

/// <summary>
/// Átmeneti és nem átmeneti hiba (BR-60, pontosítás 0.12).
/// </summary>
public sealed class HibaOsztalyozasTests
{
    [Theory]
    [InlineData(HibaJelleg.Idotullepes)]
    [InlineData(HibaJelleg.HalozatiHiba)]
    [InlineData(HibaJelleg.SoapKommunikacio)]
    public void BR60_idotullepes_halozati_es_kommunikacios_hiba_atmeneti(HibaJelleg jelleg)
    {
        Assert.Equal(HibaOsztaly.Atmeneti, HibaOsztalyozas.Osztalyoz(jelleg));
    }

    [Theory]
    [InlineData(HibaJelleg.SoapUzletiFault)]
    [InlineData(HibaJelleg.Hitelesites)]
    public void BR60_uzleti_fault_es_hitelesitesi_hiba_nem_atmeneti(HibaJelleg jelleg)
    {
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(jelleg));
    }

    [Fact]
    public void BR60_nem_besorolhato_hiba_nem_atmeneti()
    {
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(HibaJelleg.Egyeb));
    }

    [Theory]
    [InlineData(500)]
    [InlineData(502)]
    [InlineData(503)]
    [InlineData(504)]
    [InlineData(599)]
    [InlineData(408)]
    [InlineData(429)]
    public void BR60_HTTP_5xx_408_es_429_atmeneti(int statusz)
    {
        Assert.Equal(HibaOsztaly.Atmeneti, HibaOsztalyozas.Osztalyoz(HibaJelleg.HttpStatusz, statusz));
    }

    [Theory]
    [InlineData(400)]
    [InlineData(401)]
    [InlineData(403)]
    [InlineData(404)]
    [InlineData(407)]
    [InlineData(409)]
    [InlineData(428)]
    [InlineData(430)]
    [InlineData(499)]
    public void BR60_egyeb_4xx_nem_atmeneti(int statusz)
    {
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(HibaJelleg.HttpStatusz, statusz));
    }

    [Theory]
    [InlineData(200)]
    [InlineData(302)]
    [InlineData(399)]
    [InlineData(600)]
    [InlineData(0)]
    public void BR60_nem_hibat_jelzo_HTTP_kod_hiba(int statusz)
    {
        Assert.Throws<ArgumentException>(() => HibaOsztalyozas.Osztalyoz(HibaJelleg.HttpStatusz, statusz));
    }

    [Fact]
    public void BR60_HttpStatusz_kod_nelkul_hiba()
    {
        Assert.Throws<ArgumentException>(() => HibaOsztalyozas.Osztalyoz(HibaJelleg.HttpStatusz));
    }

    [Fact]
    public void BR60_kod_mas_jellegnel_hiba()
    {
        Assert.Throws<ArgumentException>(() => HibaOsztalyozas.Osztalyoz(HibaJelleg.Idotullepes, 500));
    }

    [Fact]
    public void BR60_ismeretlen_jelleg_hiba()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => HibaOsztalyozas.Osztalyoz((HibaJelleg)99));
    }
}

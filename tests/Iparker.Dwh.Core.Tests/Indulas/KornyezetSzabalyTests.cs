using Iparker.Dwh.Core.Indulas;

namespace Iparker.Dwh.Core.Tests.Indulas;

/// <summary>A környezet és a DWH-végpont egyezése (NFR-05, SPEC 4, D-05, R-04).</summary>
public sealed class KornyezetSzabalyTests
{
    [Theory]
    [InlineData("TESZT", "https://gw.int-kkszb.gov.hu/interop/DWH/v1")]
    [InlineData("TESZT", "https://GW.INT-KKSZB.GOV.HU:443/interop/DWH/v1")]
    [InlineData("TESZT", "https://gw.int-kkszb.gov.hu./interop/DWH/v1")]
    [InlineData("ELES", "https://gw.kkszb.gov.hu/interop/DWH/v1")]
    [InlineData("ELES", "https://gw.kkszb.gov.hu:443/interop/DWH/v1")]
    public void NFR05_egyezo_kornyezet_es_host_rendben(string kornyezet, string endpoint)
    {
        Assert.Null(KornyezetSzabaly.Hiba(kornyezet, new Uri(endpoint), fejlesztes: false));
    }

    [Theory]
    [InlineData("TESZT", "https://gw.kkszb.gov.hu/interop/DWH/v1")]
    [InlineData("ELES", "https://gw.int-kkszb.gov.hu/interop/DWH/v1")]
    [InlineData("ELES", "https://gw.kkszb.gov.hu.pelda.test/interop/DWH/v1")]
    [InlineData("ELES", "https://xgw.kkszb.gov.hu/interop/DWH/v1")]
    [InlineData("TESZT", "https://gw.pelda.test/DWHFileService")]
    [InlineData("TESZT", "https://localhost:9443/DWHFileService")]
    public void NFR05_elteresnel_hiba_es_a_kulcsokat_nevezi_meg(string kornyezet, string endpoint)
    {
        var hiba = KornyezetSzabaly.Hiba(kornyezet, new Uri(endpoint), fejlesztes: false);

        Assert.NotNull(hiba);
        Assert.Contains("Dwh:Kornyezet", hiba, StringComparison.Ordinal);
        Assert.Contains("NFR-05", hiba, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("https://localhost:9443/DWHFileService")]
    [InlineData("https://127.0.0.1:9443/DWHFileService")]
    [InlineData("https://[::1]:9443/DWHFileService")]
    public void NFR05_fejlesztoi_kornyezetben_a_TESZT_loopback_cimet_is_elfogad(string endpoint)
    {
        Assert.Null(KornyezetSzabaly.Hiba(KornyezetSzabaly.Teszt, new Uri(endpoint), fejlesztes: true));
    }

    [Theory]
    [InlineData("https://localhost:9443/DWHFileService")]
    [InlineData("https://gw.int-kkszb.gov.hu/interop/DWH/v1")]
    public void NFR05_az_ELES_fejlesztoi_kornyezetben_sem_fogad_el_mas_hostot(string endpoint)
    {
        Assert.NotNull(KornyezetSzabaly.Hiba(KornyezetSzabaly.Eles, new Uri(endpoint), fejlesztes: true));
    }

    [Fact]
    public void NFR05_fejlesztoi_kornyezetben_sem_fogad_el_nem_loopback_idegen_hostot()
    {
        Assert.NotNull(KornyezetSzabaly.Hiba(KornyezetSzabaly.Teszt, new Uri("https://gw.pelda.test/x"), fejlesztes: true));
    }

    [Theory]
    [InlineData("http://gw.kkszb.gov.hu/interop/DWH/v1")]
    [InlineData("/interop/DWH/v1")]
    public void NFR05_csak_abszolut_https_cim(string endpoint)
    {
        var hiba = KornyezetSzabaly.Hiba(KornyezetSzabaly.Eles, new Uri(endpoint, UriKind.RelativeOrAbsolute), fejlesztes: false);

        Assert.Equal("Dwh:Endpoint: abszolút https cím kell.", hiba);
    }

    [Fact]
    public void Ismeretlen_kornyezet_hiba()
    {
        Assert.Equal(
            "Dwh:Kornyezet: TESZT vagy ELES kell.",
            KornyezetSzabaly.Hiba("FEJLESZTES", new Uri("https://gw.int-kkszb.gov.hu/"), fejlesztes: true));
    }
}

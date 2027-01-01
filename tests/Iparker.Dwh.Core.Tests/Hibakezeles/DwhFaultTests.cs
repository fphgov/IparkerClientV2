using System.Text;
using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Tests.Hibakezeles;

/// <summary>A DWH szöveges faultjainak felismerése (BR-60a, BR-60b, pontosítás 0.26).</summary>
public sealed class DwhFaultTests
{
    [Theory]
    [InlineData("A csomag már létezik.")]
    [InlineData("A csomag már létezik")]
    [InlineData("  a CSOMAG MÁR LÉTEZIK.  ")]
    [InlineData("UploadDocumentFault: A csomag már létezik. (iparker_szallas_735638_735638_20261229_20261231.tar.gz)")]
    public void BR60b_a_csomag_mar_letezik_fault_felismerese(string szoveg)
    {
        Assert.True(DwhFault.CsomagMarLetezik(szoveg));
    }

    [Fact]
    public void BR60b_az_ekezetek_felbontott_Unicode_alakja_is_felismerheto()
    {
        var felbontott = "A csomag már létezik.".Normalize(NormalizationForm.FormD);

        Assert.True(DwhFault.CsomagMarLetezik(felbontott));
    }

    [Theory]
    [InlineData("Hiányzó metaadatok")]
    [InlineData("Hibás fájl név")]
    [InlineData("A fájlnév és a metadatok nem egyeznek (időszaktól)")]
    [InlineData("A küldő nem jogosult feltölteni ezt az adatot")]
    [InlineData("")]
    [InlineData(null)]
    public void BR60a_a_metaadat_faultok_nem_csomagnev_utkozesek(string? szoveg)
    {
        Assert.False(DwhFault.CsomagMarLetezik(szoveg));
    }
}

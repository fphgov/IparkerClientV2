using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>A csomagverzió (BR-14, R-15).</summary>
public sealed class CsomagVerzioTests
{
    [Fact]
    public void BR14_korabbi_kuldes_nelkul_0()
    {
        Assert.Equal(0, CsomagVerzio.Kovetkezo([]));
    }

    [Theory]
    [InlineData(new[] { 0 }, 1)]
    [InlineData(new[] { 0, 1 }, 2)]
    [InlineData(new[] { 2, 0, 1 }, 3)]
    public void BR14_a_legnagyobb_korabbi_sorszam_plusz_1(int[] korabbi, int vart)
    {
        Assert.Equal(vart, CsomagVerzio.Kovetkezo(korabbi));
    }

    [Fact]
    public void BR14_hezagos_sorszamoknal_a_legnagyobbtol_folytat()
    {
        // Pl. a régi kliens adataiban vagy kézi javítás után maradt hézag: nem töltjük ki, mert a név már foglalt lehet.
        Assert.Equal(6, CsomagVerzio.Kovetkezo([0, 5]));
    }

    [Fact]
    public void BR14_R15_elutasitott_kuldes_utan_ugyanarra_az_idoszakra_1_jon_nem_0()
    {
        // A régi kliens csak sikeres küldés megismétlésekor növelt, így egy elutasított (pl. 210-es) csomag után
        // ugyanazzal a névvel próbálkozott, és „A csomag már létezik.” hibát kapott (R-15). Az állapot nem számít.
        var elutasitottKuldesSorszama = 0;

        Assert.Equal(1, CsomagVerzio.Kovetkezo([elutasitottKuldesSorszama]));
    }

    [Fact]
    public void BR14_negativ_korabbi_sorszam_kivetelt_dob()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => CsomagVerzio.Kovetkezo([0, -1]));
    }
}

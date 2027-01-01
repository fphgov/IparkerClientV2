using Iparker.Dwh.Core.Allapot;

namespace Iparker.Dwh.Core.Tests.Allapot;

/// <summary>
/// A <c>FolyamatStatusz</c> kódjai és osztályai (SPEC 6.9, D-14, BR-50a, BR-51, BR-54).
/// </summary>
public sealed class FolyamatStatuszTests
{
    [Fact]
    public void D14_a_kodok_a_meglevo_adatokkal_kompatibilisek()
    {
        Assert.Equal(0, FolyamatStatusz.Feldolgozas);
        Assert.Equal(1, FolyamatStatusz.Csomagelokeszites);
        Assert.Equal(2, FolyamatStatusz.KuldesInditasa);
        Assert.Equal(3, FolyamatStatusz.Feltoltve);
        Assert.Equal(4, FolyamatStatusz.RegiStatuszHibaval);
        Assert.Equal(5, FolyamatStatusz.RegiHibaLekerdezve);
        Assert.Equal(6, FolyamatStatusz.Figyelmeztetes);
        Assert.Equal(50, FolyamatStatusz.Sikeres);
        Assert.Equal(60, FolyamatStatusz.SikertelenFeltoltes);
        Assert.Equal(203, FolyamatStatusz.HibasIdoIntervallum);
        Assert.Equal(210, FolyamatStatusz.CsomagHibas);
        Assert.Equal(901, FolyamatStatusz.Megszakadt);
        Assert.Equal(902, FolyamatStatusz.Elvetve);
        Assert.Equal(903, FolyamatStatusz.Bizonytalan);
        Assert.Equal(999, FolyamatStatusz.Ismeretlen);
    }

    [Theory]
    [InlineData(1, StatuszOsztaly.Folyamatban)]
    [InlineData(2, StatuszOsztaly.Folyamatban)]
    [InlineData(3, StatuszOsztaly.Folyamatban)]
    [InlineData(0, StatuszOsztaly.Folyamatban)]
    [InlineData(4, StatuszOsztaly.Regi)]
    [InlineData(5, StatuszOsztaly.Regi)]
    [InlineData(6, StatuszOsztaly.Sikeres)]
    [InlineData(50, StatuszOsztaly.Sikeres)]
    [InlineData(60, StatuszOsztaly.Hibas)]
    [InlineData(10, StatuszOsztaly.Hibas)]
    [InlineData(59, StatuszOsztaly.Hibas)]
    [InlineData(61, StatuszOsztaly.Hibas)]
    [InlineData(200, StatuszOsztaly.Hibas)]
    [InlineData(206, StatuszOsztaly.Hibas)]
    [InlineData(210, StatuszOsztaly.Hibas)]
    [InlineData(901, StatuszOsztaly.Hibas)]
    [InlineData(902, StatuszOsztaly.Hibas)]
    [InlineData(903, StatuszOsztaly.Egyeztetesre)]
    [InlineData(999, StatuszOsztaly.Hibas)]
    public void Az_osztaly_a_6_9_tablazat_szerint(int kod, StatuszOsztaly vart)
    {
        Assert.True(FolyamatStatusz.Ervenyes(kod));
        Assert.Equal(vart, FolyamatStatusz.Osztaly(kod));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(7)]
    [InlineData(9)]
    [InlineData(62)]
    [InlineData(199)]
    [InlineData(207)]
    [InlineData(209)]
    [InlineData(211)]
    [InlineData(900)]
    [InlineData(904)]
    [InlineData(1000)]
    public void A_tablazatban_nem_szereplo_kod_ervenytelen(int kod)
    {
        Assert.False(FolyamatStatusz.Ervenyes(kod));
        Assert.Throws<ArgumentOutOfRangeException>(() => FolyamatStatusz.Osztaly(kod));
    }

    [Theory]
    [InlineData(6, true)]
    [InlineData(50, true)]
    [InlineData(0, false)]
    [InlineData(3, false)]
    [InlineData(60, false)]
    [InlineData(903, false)]
    [InlineData(210, false)]
    public void BR54_a_6_es_az_50_egyenertekuen_sikeres(int kod, bool vart)
    {
        Assert.Equal(vart, FolyamatStatusz.SikeresE(kod));
    }

    [Theory]
    [InlineData(1, true)]
    [InlineData(2, true)]
    [InlineData(3, true)]
    [InlineData(0, true)]
    [InlineData(903, false)]
    [InlineData(901, false)]
    [InlineData(50, false)]
    [InlineData(60, false)]
    public void BR51_folyamatban_az_1_2_3_0(int kod, bool vart)
    {
        Assert.Equal(vart, FolyamatStatusz.FolyamatbanE(kod));
    }

    [Theory]
    [InlineData(60, false, true)]
    [InlineData(999, false, true)]
    [InlineData(22, true, true)]
    [InlineData(210, true, true)]
    [InlineData(50, false, false)]
    [InlineData(10, true, true)]
    [InlineData(59, true, true)]
    [InlineData(901, false, false)]
    [InlineData(903, false, false)]
    public void BR50a_a_60_helyi_kod_nem_DWH_hibakod(int kod, bool dwhHibakod, bool dwhHibas)
    {
        // A 60 helyi „Sikertelen feltöltés”; ha a DWH mégis 60-at adna, hibás állapotként átvehető (BR-50a).
        Assert.Equal(dwhHibakod, FolyamatStatusz.DwhHibakodE(kod));
        Assert.Equal(dwhHibas, FolyamatStatusz.DwhHibasE(kod));
    }
}

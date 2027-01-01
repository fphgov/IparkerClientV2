using Iparker.Dwh.Core.Statusz;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Statusz;

/// <summary>A <c>GetDocumentStatus</c> válaszának alapszintű értelmezése (SPEC 7.1, BR-50a, BR-50a2).</summary>
public sealed class DwhStatuszErtelmezesTests
{
    [Theory]
    [InlineData("0", Feldolgozas)]
    [InlineData("0: Üzenetfeldolgozás folyamatban", Feldolgozas)]
    [InlineData("50", Sikeres)]
    [InlineData("50: Sikeres adatátadás", Sikeres)]
    [InlineData(" 6 : figyelmeztetéssel", Figyelmeztetes)]
    [InlineData("203: Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)", HibasIdoIntervallum)]
    [InlineData("210: A csomag hibas", CsomagHibas)]
    [InlineData("22: checksum", 22)]
    [InlineData("61", 61)]
    [InlineData("60: pir_azon mező hibás", SikertelenFeltoltes)]
    public void BR50a_a_DWH_kodja_a_sajat_kodjara_kepzodik(string szoveg, int vart)
    {
        Assert.Equal(vart, DwhStatuszErtelmezes.Kod(szoveg));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ismeretlen állapot")]
    [InlineData(": nincs kód")]
    [InlineData("-5")]
    [InlineData("3: helyi kód")]
    [InlineData("1")]
    [InlineData("4")]
    [InlineData("207: nincs a katalógusban")]
    [InlineData("99999999999: túlcsordul")]
    public void BR50a2_helyi_ismeretlen_vagy_ertelmezhetetlen_valasz_999(string? szoveg)
    {
        Assert.Equal(Ismeretlen, DwhStatuszErtelmezes.Kod(szoveg));
    }
}

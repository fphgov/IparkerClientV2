using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Tests.Egyeztetes;

/// <summary>
/// A DWH 203-as hibaüzenetének értelmezése (BR-58/3; pontosítás 0.25): a minta a teljes szövegen, az oszlopszerkezettől
/// függetlenül. A naplósorok szintetikusak.
/// </summary>
public sealed class Hibauzenet203Tests
{
    private static readonly KuldesiIdoszak _idoszak = new(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11));

    [Theory]
    [InlineData("Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)")]
    [InlineData("iparker_szallas_735638_735638_20261210_20261212|203|Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)|x\n")]
    [InlineData("a;b;c\n203;HIBAS IDO INTERVALLUM AZ UTOLSO SIKERES INTERVALLUM (20261210-20261211);d\n")]
    [InlineData("Hibás idő intervallum az utolsó sikeres intervallum ( 20261210 - 20261211 )")]
    [InlineData("203: Hibas idointervallum az utolso sikeres intervallum (20261210 - 20261211)")]
    public void BR58_a_203_as_uzenetbol_kiolvassa_az_intervallumot(string szoveg)
    {
        var dwh = Hibauzenet203.Intervallum(szoveg);

        Assert.NotNull(dwh);
        Assert.Equal((_idoszak, IntervallumForrasa.Hibauzenet203), (dwh.Idoszak, dwh.Forras));
        Assert.Contains("20261210", dwh.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR58_az_uzenet_csak_a_megtalalt_szovegresz_a_sor_tobbi_resze_nem()
    {
        var dwh = Hibauzenet203.Intervallum("fajl_x.dat|203|Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)|egyéb adat");

        Assert.Equal("Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)", dwh!.Uzenet);
    }

    [Fact]
    public void BR58_tobb_azonos_intervallum_egyertelmu()
    {
        const string Sor = "Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)";

        Assert.Equal(_idoszak, Hibauzenet203.Intervallum(Sor + "\n" + Sor + "\n")!.Idoszak);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("210|A csomag hibas")]
    [InlineData("Hibas ido intervallum")]
    [InlineData("Hibas ido intervallum az utolso sikeres intervallum (2026121 - 20261211)")]
    [InlineData("Hibas ido intervallum az utolso sikeres intervallum (20261332 - 20261211)")]
    [InlineData("Hibas ido intervallum az utolso sikeres intervallum (20261212 - 20261211)")]
    [InlineData("Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)\nHibas ido intervallum az utolso sikeres intervallum (20261210 - 20261212)")]
    public void BR58_hianyzo_ervenytelen_vagy_ellentmondasos_intervallum_null(string? szoveg)
    {
        Assert.Null(Hibauzenet203.Intervallum(szoveg));
    }
}

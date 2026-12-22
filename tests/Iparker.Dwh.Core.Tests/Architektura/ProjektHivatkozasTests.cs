namespace Iparker.Dwh.Core.Tests.Architektura;

public sealed class ProjektHivatkozasTests
{
    [Fact]
    public void A_megoldas_projektjei_csak_megengedett_projektre_hivatkoznak()
    {
        var projektek = Megoldas.SrcProjektek();

        Assert.NotEmpty(projektek);
        Assert.Empty(ProjektHivatkozasSzabalyok.Ellenoriz(projektek));
    }

    [Theory]
    [InlineData("Iparker.Dwh.Infrastructure", "Iparker.Dwh.Core")]
    [InlineData("Iparker.Dwh.Worker", "Iparker.Dwh.Core")]
    [InlineData("Iparker.Dwh.Worker", "Iparker.Dwh.Infrastructure")]
    public void Megengedett_hivatkozas_nem_szabalysertes(string projekt, string hivatkozas)
    {
        Assert.Empty(ProjektHivatkozasSzabalyok.Ellenoriz([new ProjektInfo(projekt, [hivatkozas])]));
    }

    [Theory]
    [InlineData("Iparker.Dwh.Core", "Iparker.Dwh.Infrastructure")]
    [InlineData("Iparker.Dwh.Core", "Iparker.Dwh.Worker")]
    [InlineData("Iparker.Dwh.Infrastructure", "Iparker.Dwh.Worker")]
    public void Tiltott_hivatkozas_szabalysertes(string projekt, string hivatkozas)
    {
        var hiba = Assert.Single(ProjektHivatkozasSzabalyok.Ellenoriz([new ProjektInfo(projekt, [hivatkozas])]));

        Assert.Contains(hivatkozas, hiba, StringComparison.Ordinal);
    }

    [Fact]
    public void Ismeretlen_projekt_szabalysertes()
    {
        var hiba = Assert.Single(ProjektHivatkozasSzabalyok.Ellenoriz([new ProjektInfo("Iparker.Dwh.Uj", [])]));

        Assert.Contains("ismeretlen projekt", hiba, StringComparison.Ordinal);
    }
}

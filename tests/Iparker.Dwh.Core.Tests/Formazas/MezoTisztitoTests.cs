using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>Mezőtisztítás (BR-07a, R-14).</summary>
public sealed class MezoTisztitoTests
{
    [Theory]
    [InlineData("a|b", "a;b")]
    [InlineData("||", ";;")]
    [InlineData("első\r\nmásodik", "első  második")]
    [InlineData("a\nb", "a b")]
    [InlineData("a\rb", "a b")]
    [InlineData("x|\r\n|y", "x;  ;y")]
    public void BR07a_elvalaszto_es_sortores_csereje(string bemenet, string elvart) =>
        Assert.Equal(elvart, MezoTisztito.Tisztit(bemenet));

    [Theory]
    [InlineData("")]
    [InlineData("Kossuth tér 1.")]
    [InlineData("árvíztűrő; tükörfúrógép\t")]
    public void BR07a_tiszta_szoveg_valtozatlan(string bemenet) =>
        Assert.Same(bemenet, MezoTisztito.Tisztit(bemenet));

    [Fact]
    public void Null_bemenet_kivetelt_dob() =>
        Assert.Throws<ArgumentNullException>(() => MezoTisztito.Tisztit(null!));
}

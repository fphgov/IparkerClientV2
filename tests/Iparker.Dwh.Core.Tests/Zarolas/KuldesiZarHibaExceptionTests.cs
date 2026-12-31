using Iparker.Dwh.Core.Zarolas;

namespace Iparker.Dwh.Core.Tests.Zarolas;

/// <summary>A küldési zár hibája (BR-70): a kód, az üzenet és az átmeneti jelleg (BR-60).</summary>
public sealed class KuldesiZarHibaExceptionTests
{
    [Theory]
    [InlineData(-2, "a kérést megszakították", false)]
    [InlineData(-3, "holtpont áldozata lett", true)]
    [InlineData(-999, "paraméter- vagy egyéb hiba", false)]
    [InlineData(-7, "ismeretlen kód", false)]
    public void BR70_az_uzenet_megnevezi_az_okot_es_a_kodot(int kod, string ok, bool atmeneti)
    {
        var hiba = new KuldesiZarHibaException(kod);

        Assert.Equal(kod, hiba.Kod);
        Assert.Equal(atmeneti, hiba.Atmeneti);
        Assert.Equal($"A küldési zár (IparkerDwh) nem szerezhető meg: {ok} (kód: {kod}).", hiba.Message);
    }

    [Fact]
    public void BR70_az_eroforras_a_SPEC_szerinti()
    {
        Assert.Equal("IparkerDwh", KuldesiZar.Eroforras);
    }

    [Fact]
    public void Az_altalanos_konstruktorok_kod_nelkul()
    {
        var belso = new InvalidOperationException("belső");

        Assert.Null(new KuldesiZarHibaException().Kod);
        Assert.Equal("x", new KuldesiZarHibaException("x").Message);
        Assert.Same(belso, new KuldesiZarHibaException("x", belso).InnerException);
        Assert.False(new KuldesiZarHibaException("x").Atmeneti);
    }
}

using Iparker.Dwh.Core.Indulas;

namespace Iparker.Dwh.Core.Tests.Indulas;

/// <summary>A gateway token lejárata (SPEC 7.1, FR-43); a hibaüzenet a tokent nem tartalmazza (NFR-10).</summary>
public sealed class DwhTokenTests
{
    private static readonly DateTimeOffset _lejarat = new(2027, 1, 8, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void FR43_az_exp_mezo_a_lejarat()
    {
        Assert.Equal(_lejarat, DwhToken.Lejarat(TesztJwt.Lejarattal(_lejarat)));
    }

    [Fact]
    public void FR43_tort_masodperces_exp_lefele_kerekitve_es_a_szokozok_nem_szamitanak()
    {
        var token = TesztJwt.Payloaddal($"{{\"exp\":{_lejarat.ToUnixTimeSeconds()}.75}}");

        Assert.Equal(_lejarat, DwhToken.Lejarat($"  {token}\n"));
    }

    [Theory]
    [InlineData("nem-jwt")]
    [InlineData("a.b")]
    [InlineData("a..c")]
    [InlineData("a.b.c.d")]
    [InlineData("a.!!!.c")]
    [InlineData("a.abcde.c")]
    public void FR43_nem_JWT_token_FormatException(string token)
    {
        Assert.Throws<FormatException>(() => DwhToken.Lejarat(token));
    }

    [Theory]
    [InlineData("nem json")]
    [InlineData("[1,2]")]
    [InlineData("{\"sub\":\"x\"}")]
    [InlineData("{\"exp\":\"1798711200\"}")]
    [InlineData("{\"exp\":-5}")]
    [InlineData("{\"exp\":1e20}")]
    public void FR43_exp_nelkuli_vagy_hibas_payload_FormatException_a_token_nelkul(string payload)
    {
        var token = TesztJwt.Payloaddal(payload);

        var hiba = Assert.Throws<FormatException>(() => DwhToken.Lejarat(token));

        Assert.DoesNotContain(token.Split('.')[1], hiba.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(-1, TokenAllapot.Lejart)]
    [InlineData(0, TokenAllapot.Lejart)]
    [InlineData(60, TokenAllapot.HamarosanLejar)]
    [InlineData(30 * 24 * 3600, TokenAllapot.HamarosanLejar)]
    [InlineData((30 * 24 * 3600) + 1, TokenAllapot.Ervenyes)]
    public void FR43_allapot_a_lejarat_es_a_kuszob_szerint(int hatraMasodperc, TokenAllapot vart)
    {
        var most = _lejarat.AddSeconds(-hatraMasodperc);

        Assert.Equal(vart, DwhToken.Allapot(_lejarat, most, 30));
    }

    [Theory]
    [InlineData(-3600, 0)]
    [InlineData(3600, 0)]
    [InlineData(24 * 3600, 1)]
    [InlineData((14 * 24 * 3600) + 7200, 14)]
    public void FR43_hatralevo_napok_lefele_kerekitve(int hatraMasodperc, int vart)
    {
        Assert.Equal(vart, DwhToken.HatralevoNapok(_lejarat, _lejarat.AddSeconds(-hatraMasodperc)));
    }

    [Fact]
    public void Negativ_kuszob_hiba()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DwhToken.Allapot(_lejarat, _lejarat, -1));
    }
}

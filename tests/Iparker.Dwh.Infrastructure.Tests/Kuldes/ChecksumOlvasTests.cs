using Iparker.Dwh.Infrastructure.Kuldes;

namespace Iparker.Dwh.Infrastructure.Tests.Kuldes;

/// <summary>A tárolt checksum értelmezése (R-08, SPEC 8.1): a NULL és a <c>'null'</c> szöveges alapérték hiányzó érték.</summary>
public sealed class ChecksumOlvasTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null                            ")]
    [InlineData("NULL")]
    public void R08_a_NULL_es_a_null_szoveg_hianyzo_ertek(string? tarolt)
    {
        Assert.Null(SqlKuldesLogRepository.ChecksumOlvas(tarolt));
    }

    [Fact]
    public void R08_a_valodi_checksum_valtozatlan()
    {
        Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", SqlKuldesLogRepository.ChecksumOlvas("d41d8cd98f00b204e9800998ecf8427e"));
    }
}

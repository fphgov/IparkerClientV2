using Iparker.Dwh.Core.Szivveres;

namespace Iparker.Dwh.Core.Tests.Szivveres;

/// <summary>A <c>WorkerAllapot.Verzio</c> értéke (SPEC 8.2: <c>varchar(50)</c>).</summary>
public sealed class WorkerVerzioTests
{
    [Theory]
    [InlineData("1.2.3", "1.2.3")]
    [InlineData("0.0.0-alpha.0.24+f1e6cce26a9f7040dacca9f510f06b64e24165f1", "0.0.0-alpha.0.24")]
    [InlineData(" 1.0.0 +abc", "1.0.0")]
    [InlineData(null, "?")]
    [InlineData("", "?")]
    [InlineData("+abc", "?")]
    public void SPEC82_a_verzio_a_build_metaadat_nelkul(string? informacios, string vart) =>
        Assert.Equal(vart, WorkerVerzio.Tisztit(informacios));

    [Fact]
    public void SPEC82_a_verzio_legfeljebb_50_karakter()
    {
        var verzio = WorkerVerzio.Tisztit("1.0.0-" + new string('a', 80) + "+abc");

        Assert.Equal(WorkerVerzio.Hossz, verzio.Length);
        Assert.StartsWith("1.0.0-a", verzio, StringComparison.Ordinal);
    }
}

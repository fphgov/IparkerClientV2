using Iparker.Dwh.Core.Kuldes;

namespace Iparker.Dwh.Core.Tests.Kuldes;

/// <summary>Az állapotütközés kivétele (BR-52): megnevezi a küldést és a várt régi állapotot.</summary>
public sealed class AllapotUtkozesExceptionTests
{
    [Fact]
    public void BR52_az_uzenet_es_a_tulajdonsagok_a_kuldest_es_a_regi_allapotot_neveznek_meg()
    {
        var kivetel = new AllapotUtkozesException(10145, 2);

        Assert.Equal(10145, kivetel.KuldesLogId);
        Assert.Equal(2, kivetel.VartRegiStatusz);
        Assert.Contains("10145", kivetel.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Az_altalanos_konstruktorok_nem_toltik_ki_a_kuldest()
    {
        var belso = new InvalidOperationException("belső");

        Assert.Null(new AllapotUtkozesException().KuldesLogId);
        Assert.Equal("üzenet", new AllapotUtkozesException("üzenet").Message);
        Assert.Same(belso, new AllapotUtkozesException("üzenet", belso).InnerException);
    }
}

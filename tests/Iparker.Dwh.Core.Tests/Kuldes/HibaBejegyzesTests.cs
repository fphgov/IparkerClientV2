using Iparker.Dwh.Core.Kuldes;

namespace Iparker.Dwh.Core.Tests.Kuldes;

/// <summary>Az <c>ERRORS</c> bejegyzés (BR-64, R-17): a küldés azonosítója valós vagy NULL, soha nem 0.</summary>
public sealed class HibaBejegyzesTests
{
    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void R17_a_KuldesLogId_nem_lehet_0_vagy_negativ(int kuldesLogId)
    {
        var kivetel = Assert.Throws<ArgumentOutOfRangeException>(() => new HibaBejegyzes("hiba", "kivétel", null, kuldesLogId));

        Assert.Equal("kuldesLogId", kivetel.ParamName);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(1)]
    [InlineData(10145)]
    public void R17_a_KuldesLogId_valos_azonosito_vagy_null(int? kuldesLogId)
    {
        var bejegyzes = new HibaBejegyzes("hiba", "kivétel", "verem", kuldesLogId);

        Assert.Equal(kuldesLogId, bejegyzes.KuldesLogId);
        Assert.Equal("hiba", bejegyzes.Uzenet);
        Assert.Equal("kivétel", bejegyzes.Kivetelek);
        Assert.Equal("verem", bejegyzes.Verem);
    }

    [Fact]
    public void BR64_kivetelbol_a_regi_kliens_formajaban()
    {
        InvalidOperationException kivetel;
        try
        {
            throw new InvalidOperationException("próba");
        }
        catch (InvalidOperationException e)
        {
            kivetel = e;
        }

        var bejegyzes = HibaBejegyzes.Kivetelbol("Feltöltés sikertelen", kivetel, 42);

        Assert.Equal("Feltöltés sikertelen", bejegyzes.Uzenet);
        Assert.Equal(kivetel.ToString(), bejegyzes.Kivetelek);
        Assert.Equal(kivetel.StackTrace, bejegyzes.Verem);
        Assert.NotNull(bejegyzes.Verem);
        Assert.Equal(42, bejegyzes.KuldesLogId);
    }

    [Fact]
    public void BR64_az_EXCEPTIONLIST_kotelezo()
    {
        Assert.Throws<ArgumentNullException>(() => new HibaBejegyzes(null, null!, null, null));
        Assert.Throws<ArgumentNullException>(() => HibaBejegyzes.Kivetelbol(null, null!, null));
    }
}

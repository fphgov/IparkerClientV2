using Iparker.Dwh.Core.Szivveres;

namespace Iparker.Dwh.Core.Tests.Szivveres;

/// <summary>A szívverés egészség-szabálya (SPEC 9.4/4, 9.4/7, NFR-31, 0.23): legfeljebb 3 perces utolsó sikeres írás.</summary>
public sealed class SzivveresSzabalyTests
{
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 14, 0, 0, TimeSpan.Zero);

    [Fact]
    public void NFR31_az_utem_egy_perc_a_kuszob_harom_utem()
    {
        Assert.Equal(TimeSpan.FromMinutes(1), SzivveresSzabaly.Utem);
        Assert.Equal(3 * SzivveresSzabaly.Utem, SzivveresSzabaly.Kuszob);
    }

    [Fact]
    public void NFR31_elso_sikeres_szivveres_elott_nem_egeszseges() =>
        Assert.False(SzivveresSzabaly.Egeszseges(null, _most));

    [Theory]
    [InlineData(0, true)]
    [InlineData(60, true)]
    [InlineData(180, true)]
    [InlineData(181, false)]
    [InlineData(3600, false)]
    public void NFR31_harom_percnel_regebbi_szivveresnel_nem_egeszseges(int masodperce, bool egeszseges) =>
        Assert.Equal(egeszseges, SzivveresSzabaly.Egeszseges(_most.AddSeconds(-masodperce), _most));

    [Fact]
    public void NFR31_a_jovobeli_szivveres_oraallitas_utan_is_egeszseges() =>
        Assert.True(SzivveresSzabaly.Egeszseges(_most.AddMinutes(5), _most));
}

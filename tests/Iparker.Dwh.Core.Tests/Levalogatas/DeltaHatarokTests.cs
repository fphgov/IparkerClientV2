using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Levalogatas;

namespace Iparker.Dwh.Core.Tests.Levalogatas;

/// <summary>A delta-szűrés félig nyitott határai (BR-10a, R-01).</summary>
public sealed class DeltaHatarokTests
{
    [Fact]
    public void BR10a_tol_az_elso_nap_ejfele_igPlus1_az_utolso_napot_koveto_ejfel()
    {
        var hatarok = DeltaHatarok.Idoszakbol(new KuldesiIdoszak(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 24)));

        Assert.Equal(new DateTime(2026, 12, 12, 0, 0, 0, DateTimeKind.Unspecified), hatarok.Tol);
        Assert.Equal(new DateTime(2026, 12, 25, 0, 0, 0, DateTimeKind.Unspecified), hatarok.IgPlus1);
    }

    [Fact]
    public void BR10a_egynapos_idoszak_egy_teljes_nap()
    {
        var nap = new DateOnly(2026, 12, 24);

        var hatarok = DeltaHatarok.Idoszakbol(new KuldesiIdoszak(nap, nap));

        Assert.Equal(TimeSpan.FromDays(1), hatarok.IgPlus1 - hatarok.Tol);
    }

    [Fact]
    public void BR10a_honap_es_ev_hataron_is_a_kovetkezo_nap()
    {
        var hatarok = DeltaHatarok.Idoszakbol(new KuldesiIdoszak(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31)));

        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), hatarok.IgPlus1);
    }
}

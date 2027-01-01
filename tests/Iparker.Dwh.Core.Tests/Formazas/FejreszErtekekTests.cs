using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>Az első öt oszlop értékei (6.1).</summary>
public sealed class FejreszErtekekTests
{
    [Fact]
    public void Spec61_ertekek_mezonkent()
    {
        var fejresz = new FejreszErtekek("uzlet", new DateOnly(2026, 1, 5), new DateOnly(2026, 12, 22));

        Assert.Equal("iparker", fejresz.Ertek(FejreszMezo.SzakrendszerAzonosito));
        Assert.Equal("uzlet", fejresz.Ertek(FejreszMezo.AdatkorAzonosito));
        Assert.Equal("735638", fejresz.Ertek(FejreszMezo.CsomagPirAzonosito));
        Assert.Equal("2026-01-05", fejresz.Ertek(FejreszMezo.IdoszakTol));
        Assert.Equal("2026-12-22", fejresz.Ertek(FejreszMezo.IdoszakIg));
    }

    [Fact]
    public void Egynapos_idoszak_ervenyes()
    {
        var nap = new DateOnly(2026, 12, 22);

        Assert.Equal("2026-12-22", new FejreszErtekek("szallas", nap, nap).Ertek(FejreszMezo.IdoszakTol));
    }

    [Fact]
    public void BR10_tol_nagyobb_mint_ig_kivetelt_dob()
    {
        Assert.Throws<ArgumentException>(
            () => new FejreszErtekek("szallas", new DateOnly(2026, 12, 23), new DateOnly(2026, 12, 22)));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Szallas")]
    [InlineData("szállás")]
    public void BR06a_ervenytelen_adatkorkod_kivetelt_dob(string kod)
    {
        Assert.Throws<ArgumentException>(
            () => new FejreszErtekek(kod, new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 22)));
    }

    [Fact]
    public void Ismeretlen_mezo_kivetelt_dob()
    {
        var fejresz = new FejreszErtekek("szallas", new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 22));

        Assert.Throws<ArgumentOutOfRangeException>(() => fejresz.Ertek((FejreszMezo)99));
        Assert.Throws<ArgumentNullException>(() => new FejreszErtekek(null!, default, default));
    }
}

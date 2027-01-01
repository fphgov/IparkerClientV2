using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;

namespace Iparker.Dwh.Core.Tests.Kuldes;

/// <summary>A feltöltés metaadatai (SPEC 7.1), a konfigurációs értékek és a feladat lezárása az adatkörök eredményéből.</summary>
public sealed class FeltoltesMetaadatTests
{
    private static readonly KuldesiIdoszak _idoszak = new(new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 31));
    private static readonly KuldesBeallitasok _beallitasok = new("735638", "735638", "1.0", "1.0.622.0");

    [Fact]
    public void A_metaadat_allando_mezoi_a_regi_kliensevel_azonosak()
    {
        var m = FeltoltesMetaadat.Letrehoz(AdatkorLeirok.Uzlet, "x.tar.gz", _beallitasok, Guid.Empty, new DateTime(2027, 1, 1, 2, 30, 0), _idoszak, null);

        Assert.Equal("UZLET", m.AdatkorAzon);
        Assert.Equal(("IPARKER", "NAPI", "lokalis"), (FeltoltesMetaadat.Szakrendszer, FeltoltesMetaadat.Gyakorisag, FeltoltesMetaadat.Forras));
        Assert.True(m.Ures);
    }

    [Fact]
    public void BR21_checksummal_a_csomag_nem_ures()
    {
        var m = FeltoltesMetaadat.Letrehoz(AdatkorLeirok.Szallas, "x.tar.gz", _beallitasok, Guid.Empty, new DateTime(2027, 1, 1), _idoszak, "0123456789abcdef0123456789abcdef");

        Assert.False(m.Ures);
    }

    [Theory]
    [InlineData(2026, 12, 31, 23)]
    [InlineData(2026, 12, 30, 12)]
    public void BR15_a_feltoltes_idopontja_nem_lehet_az_idoszak_vegen_vagy_elotte(int ev, int ho, int nap, int ora)
    {
        Assert.Throws<ArgumentException>(() =>
            FeltoltesMetaadat.Letrehoz(AdatkorLeirok.Szallas, "x.tar.gz", _beallitasok, Guid.Empty, new DateTime(ev, ho, nap, ora, 0, 0), _idoszak, null));
    }

    [Theory]
    [InlineData("", "1", "1", "1")]
    [InlineData("1", " ", "1", "1")]
    [InlineData("1", "1", "", "1")]
    [InlineData("1", "1", "1", " ")]
    public void A_konfiguracios_ertekek_nem_lehetnek_uresek(string pir, string felado, string fajlVerzio, string deperszonVerzio)
    {
        Assert.ThrowsAny<ArgumentException>(() => new KuldesBeallitasok(pir, felado, fajlVerzio, deperszonVerzio));
    }

    [Fact]
    public void Lezaras_minden_adatkor_rendben_eseten_kesz_a_kuldes_azonositojaval()
    {
        var lezaras = AdatkorKuldesEredmeny.Lezaras(
        [
            new("szallas", AdatkorKuldesKimenet.Feltoltve, "Csomag feltöltve.", KuldesLogId: 10),
            new("uzlet", AdatkorKuldesKimenet.Naprakesz, "naprakész"),
        ]);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(10, lezaras.KuldesLogId);
        Assert.Equal("szallas: Csomag feltöltve.; uzlet: naprakész", lezaras.Uzenet);
    }

    [Theory]
    [InlineData(AdatkorKuldesKimenet.Blokkolt)]
    [InlineData(AdatkorKuldesKimenet.Sikertelen)]
    [InlineData(AdatkorKuldesKimenet.Bizonytalan)]
    [InlineData(AdatkorKuldesKimenet.Megszakadt)]
    [InlineData(AdatkorKuldesKimenet.MarLetezik)]
    [InlineData(AdatkorKuldesKimenet.CsomagnevUtkozes)]
    public void Lezaras_barmelyik_adatkor_hibaja_eseten_hibas(AdatkorKuldesKimenet hibas)
    {
        var lezaras = AdatkorKuldesEredmeny.Lezaras(
        [
            new("szallas", AdatkorKuldesKimenet.FuggoMiattKihagyva, "kihagyva"),
            new("uzlet", hibas, "hiba", KuldesLogId: 11),
        ]);

        Assert.False(lezaras.Sikeres);
        Assert.Equal(11, lezaras.KuldesLogId);
    }

    [Fact]
    public void Lezaras_tobb_kuldesnel_nincs_egyetlen_kuldes_azonosito()
    {
        var lezaras = AdatkorKuldesEredmeny.Lezaras(
        [
            new("szallas", AdatkorKuldesKimenet.Feltoltve, "a", KuldesLogId: 10),
            new("uzlet", AdatkorKuldesKimenet.Feltoltve, "b", KuldesLogId: 11),
        ]);

        Assert.Null(lezaras.KuldesLogId);
        Assert.Throws<ArgumentOutOfRangeException>(() => AdatkorKuldesEredmeny.Lezaras([]));
    }

    [Fact]
    public void KuldesElott_a_PotloKuldes_szabalyat_alkalmazza_az_adatkor_kuldeseire()
    {
        var tegnap = new DateOnly(2026, 12, 31);
        FeladatKuldes[] kuldesek =
        [
            new(2, 3, new KuldesiIdoszak(new DateOnly(2026, 12, 27), new DateOnly(2026, 12, 28)), Core.Allapot.FolyamatStatusz.Sikeres),
            new(1, 3, new KuldesiIdoszak(new DateOnly(2026, 12, 25), new DateOnly(2026, 12, 26)), Core.Allapot.FolyamatStatusz.Sikeres),
        ];

        var eredmeny = Assert.IsType<FeladatValidacioEredmeny.Ervenyes>(FeladatValidacio.KuldesElott(kuldesek, tegnap));

        Assert.Equal(new KuldesiIdoszak(new DateOnly(2026, 12, 29), tegnap), eredmeny.Idoszak);
    }
}

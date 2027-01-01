using System.Globalization;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>Mezőformázás a leíró szerint (BR-08, BR-07a, R-24).</summary>
public sealed class MezoFormazoTests
{
    public static TheoryData<DwhTipus, object, string> Szamok => new()
    {
        { DwhTipus.Numerikus, 42, "42" },
        { DwhTipus.Numerikus, -7, "-7" },
        { DwhTipus.Numerikus, 1234567, "1234567" },
        { DwhTipus.Numerikus, (short)12, "12" },
        { DwhTipus.Numerikus, (byte)3, "3" },
        { DwhTipus.Azonosito, 9_876_543_210L, "9876543210" },
        { DwhTipus.Azonosito, 0, "0" },
        { DwhTipus.Karakteres, 15, "15" },
    };

    public static TheoryData<object, string> Datumok => new()
    {
        { new DateTime(2026, 12, 22), "2026-12-22" },
        { new DateTime(2026, 12, 22, 23, 59, 59, 997), "2026-12-22" },
        { new DateOnly(2026, 1, 5), "2026-01-05" },
        { new DateTime(1399, 12, 31), "1399-12-31" },
        { new DateTime(1, 1, 1), "0001-01-01" },
        { new DateOnly(9999, 12, 31), "9999-12-31" },
    };

    public static TheoryData<object, string> Evek => new()
    {
        { 2025, "2025" },
        { (short)2019, "2019" },
        { 999, "0999" },
        { new DateTime(2024, 6, 30), "2024" },
        { new DateOnly(2023, 1, 1), "2023" },
    };

    public static TheoryData<DwhTipus, object> Tipushibak => new()
    {
        { DwhTipus.Logikai, 1 },
        { DwhTipus.Logikai, "1" },
        { DwhTipus.Datum, "2026-12-22" },
        { DwhTipus.Datum, 20261222 },
        { DwhTipus.Ev, "2025" },
        { DwhTipus.Numerikus, "42" },
        { DwhTipus.Numerikus, true },
        { DwhTipus.Karakteres, new DateTime(2026, 12, 22) },
        { DwhTipus.Ido, 8 },
        { DwhTipus.Azonosito, Guid.Empty },
    };

    [Theory]
    [InlineData(DwhTipus.Karakteres)]
    [InlineData(DwhTipus.Azonosito)]
    [InlineData(DwhTipus.Ido)]
    [InlineData(DwhTipus.Datum)]
    [InlineData(DwhTipus.Ev)]
    [InlineData(DwhTipus.Logikai)]
    [InlineData(DwhTipus.Numerikus)]
    public void BR08_NULL_ures_mezo(DwhTipus tipus)
    {
        Assert.Equal(string.Empty, Db(tipus, DBNull.Value));
        Assert.Equal(string.Empty, Db(tipus, null));
    }

    [Fact]
    public void BR08_NULL_helyett_a_leiro_NullErtek_erteke()
    {
        // A régi SafeGetInt NULL-ra 0-t írt (üzlet azonosítók); kompatibilitás.
        Assert.Equal("0", Db(DwhTipus.Azonosito, DBNull.Value, nullErtek: "0"));
        Assert.Equal("17", Db(DwhTipus.Azonosito, 17, nullErtek: "0"));
    }

    [Theory]
    [InlineData(DwhTipus.Karakteres, "  Kossuth tér  ", "Kossuth tér")]
    [InlineData(DwhTipus.Karakteres, "a|b\r\nc", "a;b  c")]
    [InlineData(DwhTipus.Karakteres, " \r\n|x| \n", ";x;")]
    [InlineData(DwhTipus.Karakteres, "   ", "")]
    [InlineData(DwhTipus.Ido, " 08:00 ", "08:00")]
    [InlineData(DwhTipus.Azonosito, " NTAK-123 ", "NTAK-123")]
    public void BR08_BR07a_szoveg_trimmelve_es_tisztitva(DwhTipus tipus, string nyers, string elvart) =>
        Assert.Equal(elvart, Db(tipus, nyers));

    [Theory]
    [MemberData(nameof(Szamok))]
    public void BR08_egesz_szam_kulturafuggetlenul(DwhTipus tipus, object nyers, string elvart) =>
        Assert.Equal(elvart, Db(tipus, nyers));

    [Fact]
    public void BR08_decimal_a_skalajaval_es_tizedesjellel()
    {
        // numeric(15, 2): a régi reader["x"].ToString() hu-HU alatt vesszővel, a skálát megtartva (BR-08).
        Assert.Equal("120,00", Db(DwhTipus.Numerikus, 120.00m));
        Assert.Equal("1234567,50", Db(DwhTipus.Numerikus, 1234567.50m));
        Assert.Equal("-0,25", Db(DwhTipus.Numerikus, -0.25m));
        Assert.Equal("7", Db(DwhTipus.Numerikus, 7m));
    }

    [Theory]
    [InlineData("hu-HU")]
    [InlineData("en-US")]
    [InlineData("")]
    public void BR08_az_aktualis_kultura_nem_szamit(string kultura)
    {
        var eredeti = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo(kultura);
            Assert.Equal("120,00", Db(DwhTipus.Numerikus, 120.00m));
            Assert.Equal("1234567", Db(DwhTipus.Numerikus, 1234567));
            Assert.Equal("2026-12-22", Db(DwhTipus.Datum, new DateTime(2026, 12, 22)));
        }
        finally
        {
            CultureInfo.CurrentCulture = eredeti;
        }
    }

    [Theory]
    [MemberData(nameof(Datumok))]
    public void BR08_datum_yyyy_MM_dd_1400_elott_is_valtozatlan(object nyers, string elvart) =>
        Assert.Equal(elvart, Db(DwhTipus.Datum, nyers));

    [Theory]
    [MemberData(nameof(Evek))]
    public void R24_ev_yyyy_alakban(object nyers, string elvart) =>
        Assert.Equal(elvart, Db(DwhTipus.Ev, nyers));

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(10000)]
    public void R24_ervenytelen_evszam_kivetelt_dob(int ev) =>
        Assert.Throws<MezoFormazasException>(() => Db(DwhTipus.Ev, ev));

    [Theory]
    [InlineData(true, "1")]
    [InlineData(false, "0")]
    public void BR08_logikai_1_0(bool nyers, string elvart) =>
        Assert.Equal(elvart, Db(DwhTipus.Logikai, nyers));

    [Theory]
    [MemberData(nameof(Tipushibak))]
    public void BR08_nem_illo_tipus_programhiba(DwhTipus tipus, object nyers)
    {
        var ex = Assert.Throws<MezoFormazasException>(() => Db(tipus, nyers));
        Assert.Contains("'mezo'", ex.Message, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("12345678-1-42", 8, "12345678")]
    [InlineData("12345678-1-42", 2, "12")]
    [InlineData("  12345678-1-42", 8, "12345678")]
    [InlineData("1234", 8, "1234")]
    [InlineData("", 8, "")]
    [InlineData("   ", 2, "")]
    [InlineData("1|2\n345678", 8, "1;2 3456")]
    public void DbOszlopEleje_trimmelt_szoveg_eleje(string nyers, int hossz, string elvart) =>
        Assert.Equal(elvart, MezoFormazo.Formaz(OszlopLeiro.Eleje("adoazonosito", DwhTipus.Azonosito, "adoszam", hossz), nyers));

    [Fact]
    public void DbOszlopEleje_NULL_ures_nem_szoveg_kivetel()
    {
        var oszlop = OszlopLeiro.Eleje("adoazonosito", DwhTipus.Azonosito, "adoszam", 8);
        Assert.Equal(string.Empty, MezoFormazo.Formaz(oszlop, DBNull.Value));
        Assert.Equal(string.Empty, MezoFormazo.Formaz(oszlop, null));
        Assert.Throws<MezoFormazasException>(() => MezoFormazo.Formaz(oszlop, 12345678));
    }

    [Fact]
    public void Allando_es_ures_forras_a_nyers_erteket_figyelmen_kivul_hagyja()
    {
        Assert.Equal("1", MezoFormazo.Formaz(OszlopLeiro.Allando("aktiv", DwhTipus.Logikai, "1"), "x"));
        Assert.Equal(string.Empty, MezoFormazo.Formaz(OszlopLeiro.Ures("hrsz", DwhTipus.Karakteres), "x"));
    }

    [Fact]
    public void Fejresz_oszlopot_nem_formaz()
    {
        var oszlop = new OszlopLeiro("szr_azon", DwhTipus.Karakteres, new FejreszForras(FejreszMezo.SzakrendszerAzonosito));
        Assert.Throws<ArgumentException>(() => MezoFormazo.Formaz(oszlop, null));
    }

    [Fact]
    public void Null_oszlop_kivetelt_dob() =>
        Assert.Throws<ArgumentNullException>(() => MezoFormazo.Formaz(null!, null));

    [Fact]
    public void Minden_leiro_oszlop_formazhato_NULL_ertekkel()
    {
        // A valós leírók minden nem-fejrész oszlopa kezelhető (nincs ismeretlen forrás vagy típus).
        var oszlopok = AdatkorLeirok.Osszes
            .SelectMany(a => a.Allomanyok)
            .SelectMany(a => a.Oszlopok)
            .Where(o => o.Forras is not FejreszForras);
        Assert.All(oszlopok, o => MezoFormazo.Formaz(o, DBNull.Value));
    }

    private static string Db(DwhTipus tipus, object? nyers, string? nullErtek = null) =>
        MezoFormazo.Formaz(OszlopLeiro.Db("mezo", tipus, "Mezo", nullErtek: nullErtek), nyers);
}

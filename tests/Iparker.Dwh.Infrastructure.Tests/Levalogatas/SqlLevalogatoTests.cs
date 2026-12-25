using System.Globalization;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Levalogatas;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Tests.Levalogatas;

/// <summary>Leválogatás valós MSSQL-en (BR-10a – BR-10c, R-01; SPEC 15.4): delta-határok, kapcsolt főtábla, teljes rekord.</summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class SqlLevalogatoTests
{
    private const string Mod = ForrasLeiro.UtolsoModDatuma;

    private static readonly KuldesiIdoszak _idoszak = new(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 14));

    private readonly MsSqlFixture _fixture;

    public SqlLevalogatoTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData("2026-12-11 23:59:59.997", false)]
    [InlineData("2026-12-12 00:00:00.000", true)]
    [InlineData("2026-12-14 23:59:59.997", true)]
    [InlineData("2026-12-15 00:00:00.000", false)]
    public async Task BR10a_datetime_oszlopon_a_23_59_59_997_es_a_00_00_00_hatar(string idopont, bool benne)
    {
        // Tulajdonos: R-01 szerint datetime; a régi BETWEEN itt hagyta el az utolsó nap módosításait.
        var allomany = AdatkorLeirok.Uzlet.Allomany("tulajdonos");
        Assert.Contains(allomany.Forras.Tabla, TesztSema.DatetimeDeltaTablak);

        var sorok = await EgySorralAsync(allomany, "tulaj_azon", Ido(idopont));

        Assert.Equal(benne ? 1 : 0, sorok.Count);
    }

    [Theory]
    [InlineData("2026-12-11 00:00:00.000", false)]
    [InlineData("2026-12-12 00:00:00.000", true)]
    [InlineData("2026-12-14 00:00:00.000", true)]
    [InlineData("2026-12-15 00:00:00.000", false)]
    public async Task BR10a_date_oszlopon_az_elso_es_az_utolso_nap_benne_van(string nap, bool benne)
    {
        var allomany = AdatkorLeirok.Szallas.Allomany("szhely");
        Assert.DoesNotContain(allomany.Forras.Tabla, TesztSema.DatetimeDeltaTablak);

        var sorok = await EgySorralAsync(allomany, "SzhelyAzon", Ido(nap));

        Assert.Equal(benne ? 1 : 0, sorok.Count);
    }

    [Fact]
    public async Task BR10b_uzem_csak_kapcsolt_fotablaval_egyszer_a_sajat_UtolsoModDatuma_szerint()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var benne = Ido("2026-12-13 00:00:00.000");
        var kivul = Ido("2026-12-01 00:00:00.000");

        // U1: két szálláshely hivatkozik rá → egyszer (DISTINCT). U2: nincs szálláshelye → kimarad.
        // U3: a szálláshely az időszakban módosult, az üzem nem → kimarad (az Uzem.UtolsoModDatuma számít).
        await Szhely(db, "sz1", "U1", benne);
        await Szhely(db, "sz2", "U1", benne);
        await Szhely(db, "sz3", "U3", benne);
        await Uzem(db, "U1", benne);
        await Uzem(db, "U2", benne);
        await Uzem(db, "U3", kivul);

        var sorok = await Levalogato(db).LevalogatAsync(AdatkorLeirok.Szallas.Allomany("uzem"), _idoszak, Ct);

        Assert.Equal(["U1"], sorok.Select(s => s["uzem_azon"]));
    }

    [Fact]
    public async Task Pozitiv_feltetel_a_0_a_NULL_es_a_negativ_kimarad()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var benne = Ido("2026-12-13 00:00:00.000");
        foreach (var (azon, tipus) in new (string, object?)[] { ("a", 1), ("b", 0), ("c", null), ("d", -1) })
        {
            await TesztSorok.BeszurAsync(
                db,
                "UzletKertevJell",
                new Dictionary<string, object?> { ["uzlet_azon"] = azon, ["VlatoTipusId"] = tipus, [Mod] = benne },
                Ct);
        }

        var sorok = await Levalogato(db).LevalogatAsync(AdatkorLeirok.Uzlet.Allomany("uzletkertevjell"), _idoszak, Ct);

        Assert.Equal(["a"], sorok.Select(s => s["uzlet_azon"]));
    }

    [Fact]
    public async Task BR10c_a_teljes_rekord_minden_forrasoszloppal_a_NULL_null()
    {
        var allomany = AdatkorLeirok.Szallas.Allomany("szhely");
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await TesztSorok.BeszurAsync(
            db,
            "Szhely",
            new Dictionary<string, object?> { ["SzhelyAzon"] = "sz1", ["Szhelynev"] = "Próba Ő|Ű", [Mod] = Ido("2026-12-13 00:00:00.000") },
            Ct);

        var sor = Assert.Single(await Levalogato(db).LevalogatAsync(allomany, _idoszak, Ct));

        Assert.Equal(allomany.ForrasOszlopok, sor.Keys);
        Assert.Equal("Próba Ő|Ű", sor["Szhelynev"]);
        Assert.Equal(new DateTime(2026, 12, 13, 0, 0, 0, DateTimeKind.Unspecified), sor[Mod]);
        Assert.Null(sor["Irsz"]);
    }

    [Fact]
    public async Task BR01_minden_valos_leiro_SQL_je_lefut_a_teszt_seman()
    {
        var levalogato = Levalogato(await _fixture.UjAdatbazisAsync(Ct));

        foreach (var allomany in AdatkorLeirok.Osszes.SelectMany(a => a.Allomanyok))
        {
            Assert.Empty(await levalogato.LevalogatAsync(allomany, _idoszak, Ct));
        }
    }

    private static DateTime Ido(string ertek) =>
        DateTime.ParseExact(ertek, "yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);

    private static SqlLevalogato Levalogato(string db) => new(new SqlDbKapcsolatGyar(db));

    private static Task Szhely(string db, string azon, string uzem, DateTime mod) => TesztSorok.BeszurAsync(
        db,
        "Szhely",
        new Dictionary<string, object?> { ["SzhelyAzon"] = azon, ["UzemAzon"] = uzem, [Mod] = mod },
        Ct);

    private static Task Uzem(string db, string azon, DateTime mod) => TesztSorok.BeszurAsync(
        db,
        "Uzem",
        new Dictionary<string, object?> { ["uzem_azon"] = azon, [Mod] = mod },
        Ct);

    private async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> EgySorralAsync(
        AllomanyLeiro allomany,
        string kulcsOszlop,
        DateTime mod)
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await TesztSorok.BeszurAsync(
            db,
            allomany.Forras.Tabla,
            new Dictionary<string, object?> { [kulcsOszlop] = "x1", [Mod] = mod },
            Ct);

        return await Levalogato(db).LevalogatAsync(allomany, _idoszak, Ct);
    }
}

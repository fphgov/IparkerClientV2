using Dapper;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Feladat;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Tests.Feladat;

/// <summary>
/// Az ütemezett feladat idempotens beszúrása valós MSSQL-en (SPEC 9.4/1, 0.19): üzleti naponként és típusonként
/// legfeljebb egy ütemezett feladat, a nap határa a <c>KeresIdopontja</c> budapesti napja, párhuzamos hívásnál is.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class UtemezettFeladatTests
{
    // 2026-12-31 16:00 UTC = 17:00 Budapest (téli idő).
    private static readonly DateTimeOffset _most = new(2026, 12, 31, 16, 0, 0, TimeSpan.Zero);
    private static readonly DateTime _mostHelyi = new(2026, 12, 31, 17, 0, 0, DateTimeKind.Unspecified);

    private readonly MsSqlFixture _fixture;

    public UtemezettFeladatTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public async Task SPEC941_az_utemezett_feladat_Varakozik_allapotban_adatkor_es_kero_nelkul_kerul_be()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var id = await Repo(db).UtemezettetBeszurAsync(FeladatTipus.NapiKuldes, Ct);

        var sor = Assert.Single(await FeladatokAsync(db));
        Assert.Equal(id, sor.Id);
        Assert.Equal(
            ("NapiKuldes", (int?)null, "Utemezett", FeladatAllapot.Varakozik, (string?)null, _mostHelyi, (string?)null),
            (sor.Tipus, sor.AdatkorId, sor.Forras, sor.Allapot, sor.KeroFelhasznalo, sor.KeresIdopontja, sor.Indoklas));
    }

    [Fact]
    public async Task SPEC941_idempotens_ugyanarra_a_napra_masodszor_nem_szur_be()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);

        var elso = await repo.UtemezettetBeszurAsync(FeladatTipus.NapiKuldes, Ct);
        var masodik = await repo.UtemezettetBeszurAsync(FeladatTipus.NapiKuldes, Ct);

        Assert.NotNull(elso);
        Assert.Null(masodik);
        Assert.Single(await FeladatokAsync(db));
    }

    [Fact]
    public async Task SPEC941_a_ket_tipus_egymastol_fuggetlen()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);

        Assert.NotNull(await repo.UtemezettetBeszurAsync(FeladatTipus.NapiKuldes, Ct));
        Assert.NotNull(await repo.UtemezettetBeszurAsync(FeladatTipus.StatuszLekerdezes, Ct));

        Assert.Equal(["NapiKuldes", "StatuszLekerdezes"], (await FeladatokAsync(db)).Select(f => f.Tipus));
    }

    [Theory]

    // Tegnapi feladat a nap utolsó pillanatában: a mai napot nem foglalja.
    [InlineData("2026-12-30T23:59:59.997", true)]
    [InlineData("2026-12-30T23:59:59.9999999", true)]

    // Mai feladat a nap első pillanatában és a nap vége előtt: foglalja.
    [InlineData("2026-12-31T00:00:00", false)]
    [InlineData("2026-12-31T23:59:59.997", false)]

    // Holnapi (pl. óraállítás utáni) feladat: a mai napot nem foglalja.
    [InlineData("2027-01-01T00:00:00", true)]
    public async Task SPEC941_a_nap_hatara_a_KeresIdopontja_budapesti_napja(string meglevo, bool beszur)
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await FeladatotBeirAsync(db, "NapiKuldes", "Utemezett", FeladatAllapot.Kesz, DateTime.Parse(meglevo, System.Globalization.CultureInfo.InvariantCulture));

        var id = await Repo(db).UtemezettetBeszurAsync(FeladatTipus.NapiKuldes, Ct);

        Assert.Equal(beszur, id is not null);
    }

    [Theory]
    [InlineData(FeladatAllapot.Varakozik)]
    [InlineData(FeladatAllapot.Fut)]
    [InlineData(FeladatAllapot.Hibas)]
    [InlineData(FeladatAllapot.Visszavonva)]
    public async Task SPEC941_barmilyen_allapotu_mai_utemezett_feladat_foglalja_a_napot(string allapot)
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await FeladatotBeirAsync(db, "StatuszLekerdezes", "Utemezett", allapot, new DateTime(2026, 12, 31, 1, 0, 0, DateTimeKind.Unspecified));

        Assert.Null(await Repo(db).UtemezettetBeszurAsync(FeladatTipus.StatuszLekerdezes, Ct));
    }

    [Fact]
    public async Task SPEC941_a_kezi_feladat_nem_foglalja_az_utemezett_napjat()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await FeladatotBeirAsync(db, "StatuszLekerdezes", "Kezi", FeladatAllapot.Kesz, new DateTime(2026, 12, 31, 9, 0, 0, DateTimeKind.Unspecified));

        Assert.NotNull(await Repo(db).UtemezettetBeszurAsync(FeladatTipus.StatuszLekerdezes, Ct));
    }

    [Fact]
    public async Task SPEC941_parhuzamos_hivasokbol_egy_feladat_lesz()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var eredmenyek = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Repo(db).UtemezettetBeszurAsync(FeladatTipus.NapiKuldes, Ct)));

        Assert.Single(eredmenyek, e => e is not null);
        Assert.Single(await FeladatokAsync(db));
    }

    [Theory]
    [InlineData(FeladatTipus.PotloKuldes)]
    [InlineData(FeladatTipus.Kapcsolatteszt)]
    public async Task SPEC941_csak_NapiKuldes_es_StatuszLekerdezes_utemezheto(FeladatTipus tipus)
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Repo(db).UtemezettetBeszurAsync(tipus, Ct));
        Assert.Empty(await FeladatokAsync(db));
    }

    private static SqlKuldesFeladatRepository Repo(string db) => new(new SqlDbKapcsolatGyar(db), new RogzitettIdo(_most), Budapest);

    private static async Task FeladatotBeirAsync(string db, string tipus, string forras, string allapot, DateTime keres)
    {
        // A dátum datetime2-ként: datetime-ként a 23:59:59.9999999 a következő napra kerekedne.
        var parameterek = new DynamicParameters(new { Tipus = tipus, Forras = forras, Allapot = allapot });
        parameterek.Add("Keres", keres, System.Data.DbType.DateTime2);
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) VALUES (@Tipus, @Forras, @Allapot, @Keres)",
                parameterek,
                cancellationToken: Ct));
        }
    }

    private static async Task<IReadOnlyList<FeladatSor>> FeladatokAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<FeladatSor>(new CommandDefinition(
                "SELECT Id, Tipus, AdatkorId, Forras, Allapot, KeroFelhasznalo, KeresIdopontja, Indoklas FROM KuldesFeladat ORDER BY Id",
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private sealed record FeladatSor(int Id, string Tipus, int? AdatkorId, string Forras, string Allapot, string? KeroFelhasznalo, DateTime KeresIdopontja, string? Indoklas);
}

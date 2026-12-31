using Dapper;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Iparker.Dwh.Infrastructure.Zarolas;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Tests.Zarolas;

/// <summary>
/// A küldési zár valós MSSQL-en (BR-70, FR-20). Az applock adatbázisonkénti, és minden teszt saját adatbázist kap, így a
/// tesztek nem zavarják egymást.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class SqlKuldesiZarTests
{
    private readonly MsSqlFixture _fixture;

    public SqlKuldesiZarTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BR70_ket_parhuzamos_futasbol_csak_egy_kapja_meg_a_zarat()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var egyik = Zar(db);
        var masik = Zar(db);

        var eredmenyek = await Task.WhenAll(
            egyik.MegszerezAsync(TimeSpan.Zero, Ct),
            masik.MegszerezAsync(TimeSpan.Zero, Ct));

        var megkapta = Assert.Single(eredmenyek, e => e is not null);
        Assert.Single(eredmenyek, e => e is null);
        await megkapta!.DisposeAsync();
    }

    [Fact]
    public async Task BR70_amig_a_zar_el_mas_nem_kapja_meg()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var zarolas = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        await using (zarolas)
        {
            Assert.NotNull(zarolas);
            Assert.Null(await Zar(db).MegszerezAsync(TimeSpan.FromMilliseconds(200), Ct));
        }
    }

    [Fact]
    public async Task BR70_elengedes_utan_a_zar_ujra_megszerezheto()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var elso = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(elso);
        await elso.DisposeAsync();

        Assert.False(await FoglaltAsync(db));
        var masodik = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(masodik);
        await masodik.DisposeAsync();
    }

    [Fact]
    public async Task BR70_az_ismetelt_eldobas_nem_hiba()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var zarolas = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(zarolas);
        await zarolas.DisposeAsync();
        await zarolas.DisposeAsync();

        Assert.False(await FoglaltAsync(db));
    }

    [Fact]
    public async Task BR70_varakozassal_megkapja_ha_kozben_felszabadul()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var elso = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(elso);

        var masodikFeladat = Zar(db).MegszerezAsync(TimeSpan.FromSeconds(30), Ct);
        await Task.Delay(TimeSpan.FromMilliseconds(500), Ct);
        Assert.False(masodikFeladat.IsCompleted);

        await elso.DisposeAsync();
        var masodik = await masodikFeladat;

        Assert.NotNull(masodik);
        await masodik.DisposeAsync();
    }

    [Fact]
    public async Task BR70_a_zar_mas_kapcsolatrol_is_lathato()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var zarolas = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        await using (zarolas)
        {
            Assert.NotNull(zarolas);

            // Egy másik kliens (régi kliens, második worker) ugyanígy kérné: kizárólagosan, a közös erőforrásnévvel.
            Assert.True(await FoglaltAsync(db));
        }

        Assert.False(await FoglaltAsync(db));
    }

    [Fact]
    public async Task BR70_kapcsolat_megszakadasakor_a_zar_felszabadul()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var zarolas = await Zar(db).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(zarolas);

        // A tartó folyamat elhalását a munkamenet leállítása modellezi.
        var mester = new SqlConnection(new SqlConnectionStringBuilder(db) { InitialCatalog = "master" }.ConnectionString);
        await using (mester)
        {
            var munkamenet = await mester.QuerySingleAsync<short>(new CommandDefinition(
                "SELECT request_session_id FROM sys.dm_tran_locks WHERE resource_type = 'APPLICATION' AND resource_database_id = DB_ID(@Db)",
                new { Db = new SqlConnectionStringBuilder(db).InitialCatalog },
                cancellationToken: Ct));

            // A KILL nem paraméterezhető; a munkamenet-azonosító szám a szerverről jön, nem bemenetből.
            await mester.ExecuteAsync(new CommandDefinition("KILL " + munkamenet.ToString(System.Globalization.CultureInfo.InvariantCulture), cancellationToken: Ct));
        }

        var masik = await Zar(db).MegszerezAsync(TimeSpan.FromSeconds(10), Ct);
        Assert.NotNull(masik);
        await masik.DisposeAsync();

        // A megszakadt kapcsolatú zárolás eldobása nem dob kivételt.
        await zarolas.DisposeAsync();
    }

    [Fact]
    public async Task BR70_negativ_varakozas_nem_megengedett()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => Zar(db).MegszerezAsync(TimeSpan.FromMilliseconds(-1), Ct));
    }

    private static SqlKuldesiZar Zar(string db) => new(new SqlDbKapcsolatGyar(db));

    // Megkapná-e most egy másik munkamenet a zárat (APPLOCK_TEST: 1 = igen, 0 = nem).
    private static async Task<bool> FoglaltAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat)
        {
            var megkapna = await kapcsolat.QuerySingleAsync<int>(new CommandDefinition(
                "SELECT APPLOCK_TEST('public', @Resource, 'Exclusive', 'Session')",
                new { Resource = KuldesiZar.Eroforras },
                cancellationToken: Ct));
            return megkapna == 0;
        }
    }
}

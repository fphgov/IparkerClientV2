using Dapper;
using Iparker.Dwh.Core.Szivveres;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Szivveres;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Tests.Szivveres;

/// <summary>
/// A <c>WorkerAllapot</c> írása valós MSSQL-en (SPEC 8.2, 9.4/4, 0.23): példányonként egy sor, helyi időben; a
/// gateway-tanúsítvány és a kapcsolatteszt oszlopai nem íródnak felül.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class WorkerAllapotTests
{
    // 2027-01-01 14:00 UTC = 15:00 Budapest (téli idő); 2027-07-01 10:00 UTC = 12:00 Budapest (nyári idő).
    private static readonly WorkerAllapotJelentes _elso = new(
        "gep1",
        "TESZT",
        "1.0.0",
        new DateTimeOffset(2027, 1, 1, 13, 59, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 1, 1, 14, 0, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 1, 2, 0, 30, 0, TimeSpan.Zero),
        new DateTimeOffset(2027, 7, 1, 10, 0, 0, TimeSpan.Zero));

    private readonly MsSqlFixture _fixture;

    public WorkerAllapotTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public async Task SPEC944_az_elso_szivveres_beszurja_a_sort_helyi_idoben()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Repo(db).FrissitAsync(_elso, Ct);

        var sor = Assert.Single(await SorokAsync(db));
        Assert.Equal(
            ("gep1", "TESZT", "1.0.0", Helyi(2027, 1, 1, 14, 59), Helyi(2027, 1, 1, 15, 0), Helyi(2027, 1, 2, 1, 30), Helyi(2027, 7, 1, 12, 0)),
            (sor.Peldany, sor.Kornyezet, sor.Verzio, sor.Indulas, sor.UtolsoSzivveres, sor.KovetkezoNapiFutas, sor.TokenLejarat));
        Assert.Null(sor.GatewayTanusitvanyLejarat);
        Assert.Null(sor.UtolsoKapcsolatteszt);
    }

    [Fact]
    public async Task SPEC944_a_kovetkezo_szivveres_frissiti_a_sort_es_a_tobbi_oszlop_megmarad()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);
        await repo.FrissitAsync(_elso, Ct);
        await VegrehajtAsync(
            db,
            "UPDATE WorkerAllapot SET GatewayTanusitvanyLejarat = '2028-01-01', GatewayTanusitvanyInfo = N'CN=gw', UtolsoKapcsolatteszt = N'{}'");

        await repo.FrissitAsync(_elso with { Verzio = "1.0.1", Szivveres = _elso.Szivveres.AddMinutes(1) }, Ct);

        var sor = Assert.Single(await SorokAsync(db));
        Assert.Equal(("1.0.1", Helyi(2027, 1, 1, 15, 1)), (sor.Verzio, sor.UtolsoSzivveres));
        Assert.Equal(
            (new DateTime(2028, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), "CN=gw", "{}"),
            (sor.GatewayTanusitvanyLejarat, sor.GatewayTanusitvanyInfo, sor.UtolsoKapcsolatteszt));
    }

    [Fact]
    public async Task SPEC944_peldanyonkent_kulon_sor()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);

        await repo.FrissitAsync(_elso, Ct);
        await repo.FrissitAsync(_elso with { Peldany = "gep2" }, Ct);

        Assert.Equal(["gep1", "gep2"], (await SorokAsync(db)).Select(s => s.Peldany));
    }

    [Fact]
    public async Task SPEC944_parhuzamos_elso_szivveresbol_egy_sor_lesz()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Task.WhenAll(Enumerable.Range(0, 8).Select(i => Repo(db).FrissitAsync(_elso with { Szivveres = _elso.Szivveres.AddSeconds(i) }, Ct)));

        Assert.Single(await SorokAsync(db));
    }

    [Fact]
    public async Task SPEC944_nincs_kovetkezo_napi_futas_eseten_a_datetime2_maximuma()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Repo(db).FrissitAsync(_elso with { KovetkezoNapiFutas = null }, Ct);

        Assert.Equal(SqlWorkerAllapotRepository.NincsKovetkezoFutas, Assert.Single(await SorokAsync(db)).KovetkezoNapiFutas);
    }

    [Fact]
    public async Task SPEC82_a_tul_hosszu_peldanynev_levagodik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Repo(db).FrissitAsync(_elso with { Peldany = new string('p', 150) }, Ct);

        Assert.Equal(SqlWorkerAllapotRepository.PeldanyHossz, Assert.Single(await SorokAsync(db)).Peldany.Length);
    }

    private static DateTime Helyi(int ev, int ho, int nap, int ora, int perc) => new(ev, ho, nap, ora, perc, 0, DateTimeKind.Unspecified);

    private static SqlWorkerAllapotRepository Repo(string db) => new(new SqlDbKapcsolatGyar(db), Budapest);

    private static async Task VegrehajtAsync(string db, string sql)
    {
        await using var kapcsolat = new SqlConnection(db);
        await kapcsolat.ExecuteAsync(new CommandDefinition(sql, cancellationToken: Ct));
    }

    private static async Task<IReadOnlyList<Sor>> SorokAsync(string db)
    {
        await using var kapcsolat = new SqlConnection(db);
        var sorok = await kapcsolat.QueryAsync<Sor>(new CommandDefinition("SELECT * FROM WorkerAllapot ORDER BY Peldany", cancellationToken: Ct));
        return [.. sorok];
    }

    private sealed record Sor(
        string Peldany,
        string Kornyezet,
        string Verzio,
        DateTime Indulas,
        DateTime UtolsoSzivveres,
        DateTime KovetkezoNapiFutas,
        DateTime TokenLejarat,
        DateTime? GatewayTanusitvanyLejarat,
        string? GatewayTanusitvanyInfo,
        string? UtolsoKapcsolatteszt);
}

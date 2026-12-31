using Dapper;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Tests.Kuldes;

/// <summary>Az <c>ERRORS</c> hibanapló valós MSSQL-en (BR-64, R-17, SPEC 8.1): a régi formátum, a NULL és a helyi idő.</summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class SqlHibaNaploTests
{
    // 2026-12-25 15:06 UTC = 16:06 Budapest (téli idő).
    private static readonly DateTimeOffset _most = new(2026, 12, 25, 15, 6, 0, TimeSpan.Zero);

    private readonly MsSqlFixture _fixture;

    public SqlHibaNaploTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task R17_kuldes_nelkul_a_KuldesLogId_NULL_nem_0()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Naplo(db).RogzitAsync(new HibaBejegyzes("Indulási hiba", "System.Exception: próba", null, null), Ct);

        var sor = Assert.Single(await SorokAsync(db));
        Assert.Null(sor.KuldesLogId);
        Assert.Null(sor.Verem);
    }

    [Fact]
    public async Task BR64_a_bejegyzes_a_regi_formatumban_a_kuldeshez_kotve_helyi_idovel()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Naplo(db).RogzitAsync(new HibaBejegyzes("Feltöltés sikertelen", "System.TimeoutException: túllépés", "   at X.Y()", 10145), Ct);

        var sor = Assert.Single(await SorokAsync(db));
        Assert.Equal(
            new HibaSor(sor.Id, new DateTime(2026, 12, 25, 16, 6, 0, DateTimeKind.Unspecified), "Feltöltés sikertelen", "System.TimeoutException: túllépés", "   at X.Y()", 10145),
            sor);
    }

    private static SqlHibaNaplo Naplo(string db) =>
        new(new SqlDbKapcsolatGyar(db), new RogzitettIdo(_most), TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"));

    private static async Task<IReadOnlyList<HibaSor>> SorokAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<HibaSor>(new CommandDefinition(
                "SELECT ID AS Id, ERRORDATE AS Datum, CAST(MSGDATA AS varchar(max)) AS Uzenet, CAST(EXCEPTIONLIST AS varchar(max)) AS Kivetelek, "
                + "CAST(STACKTRACE AS varchar(max)) AS Verem, KuldesLogId FROM ERRORS ORDER BY ID",
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    // A szöveg a teszt-konténer kollációjában (CP1252) ábrázolható; az élesben a DB kollációja számít.
    private sealed record HibaSor(int Id, DateTime Datum, string? Uzenet, string Kivetelek, string? Verem, int? KuldesLogId);
}

using Dapper;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Tests.Kuldes;

/// <summary>A csomagtár valós MSSQL-en (D-11, SPEC 8.2): dry-run csomag küldés nélkül, méret és helyi idő.</summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class SqlCsomagtarTests
{
    // 2027-01-01 01:30 UTC = 02:30 Budapest.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 1, 30, 0, TimeSpan.Zero);

    private readonly MsSqlFixture _fixture;

    public SqlCsomagtarTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task D11_dry_run_csomag_KuldesLogId_nelkul_a_merettel_es_helyi_idovel()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var feladatId = await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, AdatkorId, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id VALUES ('DryRun', 3, 'Kezi', 'Fut', SYSDATETIME())",
                cancellationToken: Ct));
            var csomagtar = new SqlCsomagtar(new SqlDbKapcsolatGyar(db), new RogzitettIdo(_most), TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"));

            await csomagtar.MentAsync(null, feladatId, "iparker_szallas_735638_735638_20261229_20261231.tar.gz", new byte[] { 1, 2, 3 }, Ct);

            var sor = await kapcsolat.QuerySingleAsync<(int? KuldesLogId, int KuldesFeladatId, string Fajlnev, byte[] Tartalom, int Meret, DateTime Letrehozva)>(
                new CommandDefinition("SELECT KuldesLogId, KuldesFeladatId, Fajlnev, Tartalom, Meret, Letrehozva FROM KuldesCsomag", cancellationToken: Ct));
            Assert.Null(sor.KuldesLogId);
            Assert.Equal(feladatId, sor.KuldesFeladatId);
            Assert.Equal("iparker_szallas_735638_735638_20261229_20261231.tar.gz", sor.Fajlnev);
            Assert.Equal([1, 2, 3], sor.Tartalom);
            Assert.Equal(3, sor.Meret);
            Assert.Equal(new DateTime(2027, 1, 1, 2, 30, 0), sor.Letrehozva);
        }
    }
}

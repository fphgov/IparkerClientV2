using Dapper;
using Iparker.Dwh.Infrastructure.Migracio;
using Iparker.Dwh.Worker.Indulas;
using Microsoft.Data.SqlClient;
using Testcontainers.MsSql;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A sémaverzió ellenőrzése valós MSSQL-en (D-13, SPEC 8.3): migrálatlan adatbázisnál a worker nem indul, és nem is
/// migrál magától. A konténer jelszavát a Testcontainers véletlenszerűen állítja elő; nem titok, és nem a repóban él.
/// </summary>
[Trait("Category", "Integration")]
public sealed class SemaVerzioTests : IAsyncLifetime
{
    private readonly MsSqlContainer _kontener = new MsSqlBuilder("mcr.microsoft.com/mssql/server:2022-latest").Build();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public async ValueTask InitializeAsync() => await _kontener.StartAsync().ConfigureAwait(false);

    public ValueTask DisposeAsync() => _kontener.DisposeAsync();

    [Fact]
    public async Task D13_migralatlan_adatbazisnal_a_worker_nem_indul_es_nem_migral()
    {
        var db = await UresAdatbazisAsync();
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["ConnectionStrings:Iparker"] = db }, adatbazisLepesekkel: true);

        var hiba = await Assert.ThrowsAsync<IndulasiHibaException>(() => host.StartAsync(Ct));

        Assert.Equal("Sémaverzió", hiba.Ellenorzes);
        Assert.Contains(SemaMigralo.VartVerzio, hiba.Message, StringComparison.Ordinal);
        Assert.Contains(SemaMigralo.Scriptek[0], hiba.Message, StringComparison.Ordinal);
        Assert.Contains("migrate", hiba.Message, StringComparison.Ordinal);
        Assert.Equal(0, await TablaDarabAsync(db));
    }

    private static async Task<int> TablaDarabAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM sys.tables", cancellationToken: Ct));
        }
    }

    private async Task<string> UresAdatbazisAsync()
    {
        var nev = "t" + Guid.NewGuid().ToString("N");
        var mester = new SqlConnection(_kontener.GetConnectionString());
        await using (mester.ConfigureAwait(false))
        {
            // A név csak hexa karakter: nem bemenetből jön.
            await mester.ExecuteAsync(new CommandDefinition("CREATE DATABASE [" + nev + "]", cancellationToken: Ct));
        }

        return new SqlConnectionStringBuilder(_kontener.GetConnectionString()) { InitialCatalog = nev }.ConnectionString;
    }
}

using Dapper;
using Iparker.Dwh.Infrastructure.Levalogatas;
using Iparker.Dwh.Infrastructure.Migracio;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;
using Testcontainers.MsSql;

namespace Iparker.Dwh.Infrastructure.Tests.Adatbazis;

/// <summary>
/// Egy MSSQL konténer a gyűjtemény tesztjeinek (SPEC 15.4). Minden teszt saját adatbázist kap a szintetikus sémával, így
/// a tesztek egymástól függetlenek. A jelszót a Testcontainers véletlenszerűen állítja elő; nem titok, és nem a repóban él.
/// </summary>
public sealed class MsSqlFixture : IAsyncLifetime
{
    private const string Kep = "mcr.microsoft.com/mssql/server:2022-latest";

    private readonly MsSqlContainer _kontener = new MsSqlBuilder(Kep).Build();

    public async ValueTask InitializeAsync() => await _kontener.StartAsync().ConfigureAwait(false);

    public ValueTask DisposeAsync() => _kontener.DisposeAsync();

    /// <summary>Új adatbázis a szintetikus sémával, migrálva (D-13); a kapcsolati karakterláncát adja vissza.</summary>
    public async Task<string> UjAdatbazisAsync(CancellationToken cancellationToken)
    {
        var db = await AlapAdatbazisAsync(cancellationToken).ConfigureAwait(false);
        await new SemaMigralo(db, NullLogger<SemaMigralo>.Instance).MigralAsync(cancellationToken).ConfigureAwait(false);
        return db;
    }

    /// <summary>Új adatbázis a migráció előtti éles állapotnak megfelelő szintetikus sémával, migrálás nélkül.</summary>
    public async Task<string> AlapAdatbazisAsync(CancellationToken cancellationToken)
    {
        var kapcsolatiKarakterlanc = await UresAdatbazisAsync(cancellationToken).ConfigureAwait(false);

        var db = new SqlConnection(kapcsolatiKarakterlanc);
        await using (db.ConfigureAwait(false))
        {
            foreach (var utasitas in TesztSema.CreateTableUtasitasok().Concat(KuldesTesztSema.Utasitasok()))
            {
                await db.ExecuteAsync(new CommandDefinition(utasitas, cancellationToken: cancellationToken)).ConfigureAwait(false);
            }
        }

        return kapcsolatiKarakterlanc;
    }

    /// <summary>Új, üres adatbázis (táblák nélkül).</summary>
    public async Task<string> UresAdatbazisAsync(CancellationToken cancellationToken)
    {
        var nev = "t" + Guid.NewGuid().ToString("N");

        var mester = new SqlConnection(_kontener.GetConnectionString());
        await using (mester.ConfigureAwait(false))
        {
            await mester.ExecuteAsync(new CommandDefinition($"CREATE DATABASE {LevalogatoSql.Azonosito(nev)}", cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }

        return new SqlConnectionStringBuilder(_kontener.GetConnectionString()) { InitialCatalog = nev }.ConnectionString;
    }
}

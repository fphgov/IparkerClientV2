using System.Data;
using Dapper;
using Iparker.Dwh.Infrastructure.Levalogatas;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Tests.Adatbazis;

/// <summary>Szintetikus tesztsorok beszúrása (SPEC 15.4).</summary>
internal static class TesztSorok
{
    /// <summary>Egy sor beszúrása; a dátum-idő értékek <c>datetime2</c> paraméterként mennek.</summary>
    public static async Task BeszurAsync(
        string kapcsolatiKarakterlanc,
        string tabla,
        IReadOnlyDictionary<string, object?> ertekek,
        CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        var nevek = new List<string>();
        var i = 0;
        foreach (var (oszlop, ertek) in ertekek)
        {
            var p = "p" + i++;
            nevek.Add(p);
            parameterek.Add(p, ertek, ertek is DateTime ? DbType.DateTime2 : null);
        }

        var sql = $"INSERT INTO {LevalogatoSql.Azonosito(tabla)} ("
            + string.Join(", ", ertekek.Keys.Select(LevalogatoSql.Azonosito))
            + ") VALUES ("
            + string.Join(", ", nevek.Select(n => "@" + n))
            + ")";

        var db = new SqlConnection(kapcsolatiKarakterlanc);
        await using (db.ConfigureAwait(false))
        {
            await db.ExecuteAsync(new CommandDefinition(sql, parameterek, cancellationToken: cancellationToken)).ConfigureAwait(false);
        }
    }
}

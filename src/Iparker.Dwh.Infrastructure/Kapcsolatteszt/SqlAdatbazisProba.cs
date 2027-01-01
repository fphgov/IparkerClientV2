using System.Data.Common;
using System.Globalization;
using Dapper;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt adatbázis-lépése (FR-16): kapcsolat és <c>SELECT 1</c>. A hibaüzenetbe csak a hiba száma kerül, mert
/// az SQL Server szövege a bejelentkezési nevet vagy a szerver nevét is tartalmazhatja (NFR-10).
/// </summary>
/// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
public sealed class SqlAdatbazisProba(IDbKapcsolatGyar kapcsolatGyar) : IKapcsolatProba
{
    private readonly IDbKapcsolatGyar _kapcsolatGyar = kapcsolatGyar ?? throw new ArgumentNullException(nameof(kapcsolatGyar));

    public KapcsolattesztLepes Lepes => KapcsolattesztLepes.Adatbazis;

    public async Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken)
    {
        try
        {
            var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
            await using (kapcsolat.ConfigureAwait(false))
            {
                await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT 1", cancellationToken: cancellationToken))
                    .ConfigureAwait(false);
            }

            return ProbaEredmeny.Ok("Az adatbázis elérhető.");
        }
        catch (SqlException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return ProbaEredmeny.Hiba(string.Create(CultureInfo.InvariantCulture, $"Az adatbázis nem érhető el (SQL-hiba {ex.Number})."));
        }
        catch (DbException ex) when (!cancellationToken.IsCancellationRequested)
        {
            return ProbaEredmeny.Hiba($"Az adatbázis nem érhető el ({ex.GetType().Name}).");
        }
    }
}

using System.Data;
using Dapper;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Levalogatas;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Levalogatas;

/// <summary>
/// Leválogatás SQL Serverből a leíróból épített SQL-lel (BR-10a – BR-10c). A határok <c>datetime2</c> paraméterek, így
/// <c>date</c> és <c>datetime</c> oszlopon is pontosak. A sorokat egyben tölti be: a napi delta kicsi.
/// </summary>
public sealed class SqlLevalogato : ILevalogato
{
    private readonly IDbKapcsolatGyar _kapcsolatGyar;

    public SqlLevalogato(IDbKapcsolatGyar kapcsolatGyar)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        _kapcsolatGyar = kapcsolatGyar;
    }

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> LevalogatAsync(
        AllomanyLeiro allomany,
        KuldesiIdoszak idoszak,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(allomany);

        var sql = LevalogatoSql.Epit(allomany);
        var hatarok = DeltaHatarok.Idoszakbol(idoszak);

        var parameterek = new DynamicParameters();
        parameterek.Add(LevalogatoSql.TolParameter, hatarok.Tol, DbType.DateTime2);
        parameterek.Add(LevalogatoSql.IgPlus1Parameter, hatarok.IgPlus1, DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var parancs = new CommandDefinition(sql, parameterek, cancellationToken: cancellationToken);
            var olvaso = await kapcsolat.ExecuteReaderAsync(parancs).ConfigureAwait(false);
            await using (olvaso.ConfigureAwait(false))
            {
                // A kulcs a leíró oszlopneve, nem az, amit a szerver visszaad (a kolláció kis-nagybetűt nem különböztet meg).
                var oszlopok = allomany.ForrasOszlopok;
                var sorok = new List<IReadOnlyDictionary<string, object?>>();

                while (await olvaso.ReadAsync(cancellationToken).ConfigureAwait(false))
                {
                    var sor = new Dictionary<string, object?>(oszlopok.Count, StringComparer.Ordinal);
                    for (var i = 0; i < oszlopok.Count; i++)
                    {
                        sor[oszlopok[i]] = olvaso.IsDBNull(i) ? null : olvaso.GetValue(i);
                    }

                    sorok.Add(sor);
                }

                return sorok;
            }
        }
    }
}

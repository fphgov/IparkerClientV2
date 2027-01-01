using System.Data;
using Dapper;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt adatbázis-igényei SQL Serveren, Dapperrel (FR-16, SPEC 8.2, 0.27). Rögzített SQL, csak paraméterekkel.
/// </summary>
/// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
public sealed class SqlKapcsolattesztRepository(IDbKapcsolatGyar kapcsolatGyar) : IKapcsolattesztRepository
{
    /// <summary>A <c>WorkerAllapot.Peldany</c> oszlop hossza (8.2).</summary>
    private const int PeldanyHossz = 100;

    // A régi rekordokban az üres vagy 'null' szöveg is előfordulhat (mint a Checksumnál, 8.1): az nem documentId.
    private const string UtolsoDokumentumSql =
        "SELECT TOP (1) Id AS KuldesLogId, UzenetAzonosito AS DocumentId FROM KuldesLog "
        + "WHERE UzenetAzonosito IS NOT NULL AND LTRIM(RTRIM(UzenetAzonosito)) NOT IN ('', 'null') ORDER BY Id DESC";

    // Csak a kapcsolatteszt oszlopa (0.23: a szívverés a sajátjait írja, ez a többit nem bántja).
    private const string MentSql = "UPDATE WorkerAllapot SET UtolsoKapcsolatteszt = @Json WHERE Peldany = @Peldany";

    private readonly IDbKapcsolatGyar _kapcsolatGyar = kapcsolatGyar ?? throw new ArgumentNullException(nameof(kapcsolatGyar));

    public async Task<IsmertDokumentum?> UtolsoDokumentumAsync(CancellationToken cancellationToken)
    {
        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sor = await kapcsolat.QuerySingleOrDefaultAsync<Sor>(
                new CommandDefinition(UtolsoDokumentumSql, cancellationToken: cancellationToken)).ConfigureAwait(false);
            return sor is null ? null : new IsmertDokumentum(sor.KuldesLogId, sor.DocumentId.Trim());
        }
    }

    public async Task<bool> EredmenytMentAsync(string peldany, string json, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(peldany);
        ArgumentException.ThrowIfNullOrWhiteSpace(json);
        var parameterek = new DynamicParameters();
        parameterek.Add("Peldany", peldany.Length > PeldanyHossz ? peldany[..PeldanyHossz] : peldany, DbType.String, size: PeldanyHossz);
        parameterek.Add("Json", json, DbType.String, size: -1);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.ExecuteAsync(new CommandDefinition(MentSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return sorok > 0;
        }
    }

    private sealed record Sor(int KuldesLogId, string DocumentId);
}

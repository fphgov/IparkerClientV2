using System.Data;
using Dapper;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Statusz;

/// <summary>
/// A DWH hibanaplóinak tára SQL Serveren (<c>DwhHibanaplo</c>, SPEC 8.2, FR-04). A <c>Letoltve</c> helyi idő (SPEC 8,
/// 0.14).
/// </summary>
public sealed class SqlDwhHibanaploRepository : IDwhHibanaploRepository
{
    private const string Beszur = """
        INSERT INTO dbo.DwhHibanaplo (KuldesLogId, Fajlnev, Tartalom, Letoltve)
        VALUES (@KuldesLogId, @Fajlnev, @Tartalom, @Letoltve);
        """;

    private readonly IDbKapcsolatGyar _kapcsolatGyar;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a tárat.</summary>
    /// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az időbélyeg időzónája (Europe/Budapest).</param>
    public SqlDwhHibanaploRepository(IDbKapcsolatGyar kapcsolatGyar, TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _kapcsolatGyar = kapcsolatGyar;
        _ido = ido;
        _zona = zona;
    }

    public async Task MentAsync(int kuldesLogId, string fajlnev, string tartalom, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(kuldesLogId);
        ArgumentNullException.ThrowIfNull(fajlnev);
        ArgumentNullException.ThrowIfNull(tartalom);

        var parameterek = new DynamicParameters();
        parameterek.Add("KuldesLogId", kuldesLogId, DbType.Int32);
        parameterek.Add("Fajlnev", fajlnev, DbType.String, size: 256);
        parameterek.Add("Tartalom", tartalom, DbType.String, size: -1);
        parameterek.Add("Letoltve", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(Beszur, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }
}

using System.Data;
using Dapper;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Kuldes;

/// <summary>
/// Az <c>ERRORS</c> hibanapló SQL Serveren, a régi kliens formátumában (BR-64, SPEC 8.1). A <c>KuldesLogId</c> pozitív vagy
/// NULL (R-17, a <see cref="HibaBejegyzes"/> garantálja); az <c>ERRORDATE</c> helyi idő (SPEC 8, 0.14).
/// </summary>
public sealed class SqlHibaNaplo : IHibaNaplo
{
    private readonly IDbKapcsolatGyar _kapcsolatGyar;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a hibanaplót.</summary>
    /// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az időbélyeg időzónája (Europe/Budapest).</param>
    public SqlHibaNaplo(IDbKapcsolatGyar kapcsolatGyar, TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _kapcsolatGyar = kapcsolatGyar;
        _ido = ido;
        _zona = zona;
    }

    public async Task RogzitAsync(HibaBejegyzes bejegyzes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(bejegyzes);

        // A text oszlopokba nvarchar(max) paraméter megy; a szerver az oszlop kollációjára alakítja.
        var parameterek = new DynamicParameters();
        parameterek.Add("Datum", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);
        parameterek.Add("Msgdata", bejegyzes.Uzenet, DbType.String, size: -1);
        parameterek.Add("Kivetelek", bejegyzes.Kivetelek, DbType.String, size: -1);
        parameterek.Add("Verem", bejegyzes.Verem, DbType.String, size: -1);
        parameterek.Add("KuldesLogId", bejegyzes.KuldesLogId, DbType.Int32);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(KuldesLogSql.HibaBeszur, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }
}

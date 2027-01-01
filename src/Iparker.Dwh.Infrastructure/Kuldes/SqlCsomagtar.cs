using System.Data;
using Dapper;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Kuldes;

/// <summary>
/// A csomagtár SQL Serveren (<c>KuldesCsomag</c>, D-11, SPEC 8.2). A <c>Letrehozva</c> helyi idő (SPEC 8, 0.14); a
/// megőrzés szerinti takarítás a T-2.9-ben.
/// </summary>
public sealed class SqlCsomagtar : ICsomagtar
{
    private const string Beszur = """
        INSERT INTO dbo.KuldesCsomag (KuldesLogId, KuldesFeladatId, Fajlnev, Tartalom, Meret, Letrehozva)
        VALUES (@KuldesLogId, @KuldesFeladatId, @Fajlnev, @Tartalom, @Meret, @Letrehozva);
        """;

    private readonly IDbKapcsolatGyar _kapcsolatGyar;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a csomagtárat.</summary>
    /// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az időbélyeg időzónája (Europe/Budapest).</param>
    public SqlCsomagtar(IDbKapcsolatGyar kapcsolatGyar, TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _kapcsolatGyar = kapcsolatGyar;
        _ido = ido;
        _zona = zona;
    }

    public async Task MentAsync(
        int? kuldesLogId,
        int kuldesFeladatId,
        string fajlnev,
        ReadOnlyMemory<byte> tartalom,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(fajlnev);

        var parameterek = new DynamicParameters();
        parameterek.Add("KuldesLogId", kuldesLogId, DbType.Int32);
        parameterek.Add("KuldesFeladatId", kuldesFeladatId, DbType.Int32);
        parameterek.Add("Fajlnev", fajlnev, DbType.AnsiString, size: 256);
        parameterek.Add("Tartalom", tartalom.ToArray(), DbType.Binary, size: -1);
        parameterek.Add("Meret", tartalom.Length, DbType.Int32);
        parameterek.Add("Letrehozva", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(Beszur, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }
}

using System.Data;
using Dapper;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Feladat;

/// <summary>
/// A <c>KuldesFeladat</c> SQL Serveren, Dapperrel (SPEC 8.2). Az időbélyegek helyi időben (SPEC 8, 0.14).
/// </summary>
public sealed class SqlKuldesFeladatRepository : IKuldesFeladatRepository
{
    // Rögzített szöveg, csak paraméterekkel. A táblán nincs trigger, az OUTPUT INSERTED használható (0001 migráció).
    private const string FutokatLezarSql =
        "UPDATE KuldesFeladat SET Allapot = @Hibas, BefejezesIdopontja = @Most, EredmenyUzenet = @Uzenet "
        + "OUTPUT INSERTED.Id WHERE Allapot = @Fut";

    private readonly IDbKapcsolatGyar _kapcsolatGyar;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a repót.</summary>
    /// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az időbélyegek időzónája (Europe/Budapest).</param>
    public SqlKuldesFeladatRepository(IDbKapcsolatGyar kapcsolatGyar, TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _kapcsolatGyar = kapcsolatGyar;
        _ido = ido;
        _zona = zona;
    }

    public async Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(uzenet);

        var parameterek = new DynamicParameters();
        parameterek.Add("Hibas", FeladatAllapot.Hibas, DbType.AnsiString, size: 20);
        parameterek.Add("Fut", FeladatAllapot.Fut, DbType.AnsiString, size: 20);
        parameterek.Add("Most", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);
        parameterek.Add("Uzenet", uzenet, DbType.String);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var idk = await kapcsolat.QueryAsync<int>(
                new CommandDefinition(FutokatLezarSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return [.. idk.Order()];
        }
    }
}

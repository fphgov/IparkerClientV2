using System.Data;
using Dapper;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Szivveres;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Szivveres;

/// <summary>
/// A <c>WorkerAllapot</c> SQL Serveren, Dapperrel (SPEC 8.2, 9.4/4). Az időbélyegek helyi időben (SPEC 8, 0.14).
/// </summary>
public sealed class SqlWorkerAllapotRepository : IWorkerAllapotRepository
{
    /// <summary>A <c>Peldany</c> oszlop hossza (8.2).</summary>
    internal const int PeldanyHossz = 100;

    /// <summary>A <c>Kornyezet</c> oszlop hossza (8.2).</summary>
    internal const int KornyezetHossz = 10;

    /// <summary>
    /// A <c>KovetkezoNapiFutas</c> értéke, ha a cron kifejezésnek nincs több időpontja: az oszlop NOT NULL (0006
    /// migráció), ezért a <c>datetime2</c> legnagyobb értéke jelzi, hogy nincs következő futás.
    /// </summary>
    internal static readonly DateTime NincsKovetkezoFutas = new(9999, 12, 31, 23, 59, 59, DateTimeKind.Unspecified);

    // Rögzített szöveg, csak paraméterekkel. Egy utasítás; a HOLDLOCK a beszúrás és a frissítés közötti versenyt zárja ki.
    // Csak a saját oszlopait írja: a GatewayTanusitvany* (BR-65d) és az UtolsoKapcsolatteszt változatlan marad (0.23).
    private const string FrissitSql =
        "MERGE WorkerAllapot WITH (HOLDLOCK) AS c USING (SELECT @Peldany AS Peldany) AS f ON c.Peldany = f.Peldany "
        + "WHEN MATCHED THEN UPDATE SET Kornyezet = @Kornyezet, Verzio = @Verzio, Indulas = @Indulas, UtolsoSzivveres = @Szivveres, "
        + "KovetkezoNapiFutas = @KovetkezoNapiFutas, TokenLejarat = @TokenLejarat "
        + "WHEN NOT MATCHED THEN INSERT (Peldany, Kornyezet, Verzio, Indulas, UtolsoSzivveres, KovetkezoNapiFutas, TokenLejarat) "
        + "VALUES (@Peldany, @Kornyezet, @Verzio, @Indulas, @Szivveres, @KovetkezoNapiFutas, @TokenLejarat);";

    private readonly IDbKapcsolatGyar _kapcsolatGyar;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a repót.</summary>
    /// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
    /// <param name="zona">Az időbélyegek időzónája (Europe/Budapest).</param>
    public SqlWorkerAllapotRepository(IDbKapcsolatGyar kapcsolatGyar, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        ArgumentNullException.ThrowIfNull(zona);
        _kapcsolatGyar = kapcsolatGyar;
        _zona = zona;
    }

    public async Task FrissitAsync(WorkerAllapotJelentes jelentes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(jelentes);
        ArgumentException.ThrowIfNullOrWhiteSpace(jelentes.Peldany);
        ArgumentException.ThrowIfNullOrWhiteSpace(jelentes.Kornyezet);
        ArgumentException.ThrowIfNullOrWhiteSpace(jelentes.Verzio);

        var parameterek = new DynamicParameters();
        parameterek.Add("Peldany", Vag(jelentes.Peldany, PeldanyHossz), DbType.String, size: PeldanyHossz);
        parameterek.Add("Kornyezet", Vag(jelentes.Kornyezet, KornyezetHossz), DbType.AnsiString, size: KornyezetHossz);
        parameterek.Add("Verzio", Vag(jelentes.Verzio, WorkerVerzio.Hossz), DbType.AnsiString, size: WorkerVerzio.Hossz);
        parameterek.Add("Indulas", Helyi(jelentes.Indulas), DbType.DateTime2);
        parameterek.Add("Szivveres", Helyi(jelentes.Szivveres), DbType.DateTime2);
        parameterek.Add(
            "KovetkezoNapiFutas",
            jelentes.KovetkezoNapiFutas is { } k ? Helyi(k) : NincsKovetkezoFutas,
            DbType.DateTime2);
        parameterek.Add("TokenLejarat", Helyi(jelentes.TokenLejarat), DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(FrissitSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }

    private static string Vag(string ertek, int hossz) => ertek.Length > hossz ? ertek[..hossz] : ertek;

    private DateTime Helyi(DateTimeOffset idopont) => UzletiNap.HelyiIdopont(idopont, _zona);
}

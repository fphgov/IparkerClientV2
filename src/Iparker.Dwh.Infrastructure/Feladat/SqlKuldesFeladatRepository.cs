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
    /// <summary>A <c>WorkerPeldany</c> oszlop hossza (8.2).</summary>
    internal const int WorkerPeldanyHossz = 100;

    // Rögzített szöveg, csak paraméterekkel. A táblán nincs trigger, az OUTPUT INSERTED használható (0001 migráció).
    private const string FutokatLezarSql =
        "UPDATE KuldesFeladat SET Allapot = @Hibas, BefejezesIdopontja = @Most, EredmenyUzenet = @Uzenet "
        + "OUTPUT INSERTED.Id WHERE Allapot = @Fut";

    // Idempotens beszúrás (9.4/1, 0.19): az UPDLOCK + HOLDLOCK a vizsgált tartományt az utasítás végéig zárolja, így két
    // párhuzamos hívásból egy sor lesz. A nap határa félig nyitott intervallum (BETWEEN nélkül, vö. BR-10a).
    private const string UtemezettetBeszurSql =
        "INSERT INTO KuldesFeladat (Tipus, AdatkorId, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id "
        + "SELECT @Tipus, NULL, @Utemezett, @Varakozik, @Most WHERE NOT EXISTS (SELECT 1 FROM KuldesFeladat WITH (UPDLOCK, HOLDLOCK) "
        + "WHERE Tipus = @Tipus AND Forras = @Utemezett AND KeresIdopontja >= @Nap AND KeresIdopontja < @NapPlus1)";

    // Atomikus kivétel (9.4/2): a CTE a legrégebbi várakozó sort zárolja (UPDLOCK), a más által zároltat átugorja
    // (READPAST), így két párhuzamos hívás nem kapja ugyanazt.
    private const string KovetkezotKiveszSql =
        "WITH k AS (SELECT TOP (1) Id, Allapot, KezdesIdopontja, WorkerPeldany, Tipus, Forras, AdatkorId, Parameterek, Indoklas, KeresIdopontja "
        + "FROM KuldesFeladat WITH (UPDLOCK, READPAST, ROWLOCK) WHERE Allapot = @Varakozik ORDER BY KeresIdopontja, Id) "
        + "UPDATE k SET Allapot = @Fut, KezdesIdopontja = @Most, WorkerPeldany = @WorkerPeldany "
        + "OUTPUT INSERTED.Id, INSERTED.Tipus, INSERTED.Forras, INSERTED.AdatkorId, INSERTED.Parameterek, INSERTED.Indoklas, INSERTED.KeresIdopontja";

    // Csak futó feladatot zár le; a KuldesLogId NULL paramétere nem törli a meglévőt.
    private const string LezarSql =
        "UPDATE KuldesFeladat SET Allapot = @Allapot, BefejezesIdopontja = @Most, EredmenyUzenet = @Uzenet, "
        + "KuldesLogId = COALESCE(@KuldesLogId, KuldesLogId) WHERE Id = @Id AND Allapot = @Fut";

    private const string LekerSql =
        "SELECT Id, Tipus, AdatkorId, Parameterek, Allapot, EredmenyUzenet FROM KuldesFeladat WHERE Id = @Id";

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

    public async Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken)
    {
        if (tipus is not (FeladatTipus.NapiKuldes or FeladatTipus.StatuszLekerdezes))
        {
            throw new ArgumentOutOfRangeException(nameof(tipus), tipus, "Ütemezett feladat csak NapiKuldes vagy StatuszLekerdezes lehet (9.4/1).");
        }

        var most = UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona);
        var nap = most.Date;

        var parameterek = new DynamicParameters();
        parameterek.Add("Tipus", tipus.ToString(), DbType.AnsiString, size: 40);
        parameterek.Add("Utemezett", nameof(FeladatForras.Utemezett), DbType.AnsiString, size: 20);
        parameterek.Add("Varakozik", FeladatAllapot.Varakozik, DbType.AnsiString, size: 20);
        parameterek.Add("Most", most, DbType.DateTime2);
        parameterek.Add("Nap", nap, DbType.DateTime2);
        parameterek.Add("NapPlus1", nap.AddDays(1), DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.QuerySingleOrDefaultAsync<int?>(
                new CommandDefinition(UtemezettetBeszurSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }

    public async Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerPeldany);

        var parameterek = new DynamicParameters();
        parameterek.Add("Varakozik", FeladatAllapot.Varakozik, DbType.AnsiString, size: 20);
        parameterek.Add("Fut", FeladatAllapot.Fut, DbType.AnsiString, size: 20);
        parameterek.Add("Most", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);
        parameterek.Add(
            "WorkerPeldany",
            workerPeldany.Length > WorkerPeldanyHossz ? workerPeldany[..WorkerPeldanyHossz] : workerPeldany,
            DbType.String,
            size: WorkerPeldanyHossz);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.QuerySingleOrDefaultAsync<KivettFeladat>(
                new CommandDefinition(KovetkezotKiveszSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }

    public async Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(lezaras);
        if (lezaras.Allapot is not (FeladatAllapot.Kesz or FeladatAllapot.Hibas))
        {
            throw new ArgumentException("Futó feladat csak Kesz vagy Hibas állapotba zárható (8.2).", nameof(lezaras));
        }

        var parameterek = new DynamicParameters();
        parameterek.Add("Id", kuldesFeladatId, DbType.Int32);
        parameterek.Add("Allapot", lezaras.Allapot, DbType.AnsiString, size: 20);
        parameterek.Add("Fut", FeladatAllapot.Fut, DbType.AnsiString, size: 20);
        parameterek.Add("Most", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);
        parameterek.Add("Uzenet", lezaras.Uzenet, DbType.String);
        parameterek.Add("KuldesLogId", lezaras.KuldesLogId, DbType.Int32);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.ExecuteAsync(
                new CommandDefinition(LezarSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return sorok == 1;
        }
    }

    public async Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("Id", kuldesFeladatId, DbType.Int32);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.QuerySingleOrDefaultAsync<TaroltFeladat>(
                new CommandDefinition(LekerSql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }
}

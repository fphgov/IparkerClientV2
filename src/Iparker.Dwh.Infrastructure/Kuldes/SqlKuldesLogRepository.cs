using System.Data;
using System.Data.Common;
using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Infrastructure.Adatbazis;

namespace Iparker.Dwh.Infrastructure.Kuldes;

/// <summary>
/// A <c>KuldesLog</c> és a <c>KuldesLogEsemeny</c> SQL Serveren, Dapperrel (SPEC 8.1, 8.2). Az állapotváltás és az esemény
/// egy tranzakcióban íródik (BR-52); az időbélyegek helyi időben (SPEC 8, 0.14).
/// </summary>
public sealed class SqlKuldesLogRepository : IKuldesLogRepository, IEgyeztetesRepository
{
    /// <summary>A <c>Checksum</c> oszlop szöveges alapértéke (<c>DEFAULT ('null')</c>, SPEC 8.1): hiányzó érték.</summary>
    internal const string NullSzoveg = "null";

    // BR-59b: az esemény üzenete „[Egyeztetes] …” (AllapotValtas.EsemenyUzenet); a LIKE-ban a „[” karakterosztály, ezért
    // „[[]”-ként szerepel.
    private const string EgyeztetesForrasMinta = "[[]" + nameof(ValtasForrasa.Egyeztetes) + "]%";

    private const int ChecksumHossz = 32;
    private const int FajlnevHossz = 256;
    private const int UzenetAzonositoHossz = 64;
    private const int FeladasAzonositoHossz = 36;

    private readonly IDbKapcsolatGyar _kapcsolatGyar;
    private readonly AllapotGep _allapotGep;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a repót.</summary>
    /// <param name="kapcsolatGyar">Az adatbázis-kapcsolat.</param>
    /// <param name="allapotGep">Az állapotgép (BR-52, BR-53).</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az időbélyegek időzónája (Europe/Budapest, SPEC 8, 0.14).</param>
    public SqlKuldesLogRepository(IDbKapcsolatGyar kapcsolatGyar, AllapotGep allapotGep, TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        ArgumentNullException.ThrowIfNull(allapotGep);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _kapcsolatGyar = kapcsolatGyar;
        _allapotGep = allapotGep;
        _ido = ido;
        _zona = zona;
    }

    public async Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("Id", kuldesLogId, DbType.Int32);

        return await EgySorAsync(KuldesLogSql.Leker, parameterek, cancellationToken).ConfigureAwait(false);
    }

    public async Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("AdatkorId", adatkorId, DbType.Int32);
        parameterek.Add("Sikeres", FolyamatStatusz.Sikeres, DbType.Int32);
        parameterek.Add("Figyelmeztetes", FolyamatStatusz.Figyelmeztetes, DbType.Int32);

        return await EgySorAsync(KuldesLogSql.UtolsoSikeres, parameterek, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("Csomagelokeszites", FolyamatStatusz.Csomagelokeszites, DbType.Int32);
        parameterek.Add("KuldesInditasa", FolyamatStatusz.KuldesInditasa, DbType.Int32);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<Sor>(
                new CommandDefinition(KuldesLogSql.HelyiFolyamatban, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return [.. sorok.Select(Modell)];
        }
    }

    public async Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("AdatkorId", adatkorId, DbType.Int32);
        parameterek.Add("Megszakadt", FolyamatStatusz.Megszakadt, DbType.Int32);
        parameterek.Add("KuldesInditasa", FolyamatStatusz.KuldesInditasa, DbType.Int32);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<FeladatKuldesSor>(
                new CommandDefinition(KuldesLogSql.FeladatKuldesek, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return [.. sorok.Select(FeladatKuldesModell)];
        }
    }

    public async Task<IReadOnlyList<int>> KorabbiSorszamokAsync(
        int adatkorId,
        KuldesiIdoszak idoszak,
        CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("AdatkorId", adatkorId, DbType.Int32);
        parameterek.Add("Tol", Nap(idoszak.Tol), DbType.Date);
        parameterek.Add("Ig", Nap(idoszak.Ig), DbType.Date);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorszamok = await kapcsolat.QueryAsync<int>(
                new CommandDefinition(KuldesLogSql.KorabbiSorszamok, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return [.. sorszamok];
        }
    }

    public async Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(kuldes);
        ArgumentOutOfRangeException.ThrowIfNegative(kuldes.KuldesSorszama, nameof(kuldes));
        ChecksumEllenoriz(kuldes.Checksum, nameof(kuldes));

        var parameterek = new DynamicParameters();
        parameterek.Add("IdoszakEleje", Nap(kuldes.Idoszak.Tol), DbType.Date);
        parameterek.Add("IdoszakVege", Nap(kuldes.Idoszak.Ig), DbType.Date);
        parameterek.Add("KuldesSorszama", kuldes.KuldesSorszama, DbType.Int32);
        parameterek.Add("Checksum", kuldes.Checksum, DbType.AnsiStringFixedLength, size: ChecksumHossz);
        parameterek.Add("Fajlnev", kuldes.Fajlnev, DbType.AnsiString, size: FajlnevHossz);
        parameterek.Add("Ures", kuldes.Ures, DbType.Boolean);
        parameterek.Add("FolyamatStatuszId", FolyamatStatusz.Csomagelokeszites, DbType.Int32);
        parameterek.Add("FeladasAzonosito", kuldes.FeladasAzonosito.ToString("D"), DbType.AnsiStringFixedLength, size: FeladasAzonositoHossz);
        parameterek.Add("AdatkorId", kuldes.AdatkorId, DbType.Int32);
        parameterek.Add("KuldesIdopontja", UzletiNap.HelyiIdopont(_ido.GetUtcNow(), _zona), DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var tranzakcio = await kapcsolat.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (tranzakcio.ConfigureAwait(false))
            {
                var id = await kapcsolat.ExecuteScalarAsync<int>(
                    new CommandDefinition(KuldesLogSql.Letrehoz, parameterek, tranzakcio, cancellationToken: cancellationToken))
                    .ConfigureAwait(false);

                // Az esemény a már ismert azonosítóval készül: 0-s vagy kitalált Id nem kerülhet bele (R-17).
                var valtas = _allapotGep.Valt(id, null, FolyamatStatusz.Csomagelokeszites, ValtasForrasa.Kuldes, kuldesFeladatId: kuldesFeladatId)
                    ?? throw new InvalidOperationException("Az új küldés eseménye nem jött létre.");
                await EsemenytIrAsync(kapcsolat, tranzakcio, valtas, cancellationToken).ConfigureAwait(false);

                await tranzakcio.CommitAsync(cancellationToken).ConfigureAwait(false);
                return id;
            }
        }
    }

    public async Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(valtas);
        var parameterek = ValtasParameterek(valtas, mezok);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var tranzakcio = await kapcsolat.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (tranzakcio.ConfigureAwait(false))
            {
                // Hiba esetén nincs commit: a tranzakció lezárásakor visszagörgetődik.
                await ValtastIrAsync(kapcsolat, tranzakcio, valtas, parameterek, cancellationToken).ConfigureAwait(false);
                await tranzakcio.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    public async Task<IReadOnlyList<KuldesAllapot>> EgyeztetesKuldesekAsync(int adatkorId, CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("AdatkorId", adatkorId, DbType.Int32);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<EgyeztetesSor>(
                new CommandDefinition(KuldesLogSql.EgyeztetesKuldesek, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return [.. sorok.Select(EgyeztetesModell)];
        }
    }

    public async Task<int> MaiEgyeztetesekSzamaAsync(int adatkorId, DateOnly nap, CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("AdatkorId", adatkorId, DbType.Int32);
        parameterek.Add("Sikeres", FolyamatStatusz.Sikeres, DbType.Int32);
        parameterek.Add("ForrasMinta", EgyeztetesForrasMinta, DbType.String);
        parameterek.Add("NapEleje", Nap(nap), DbType.DateTime2);
        parameterek.Add("KovetkezoNap", Nap(nap.AddDays(1)), DbType.DateTime2);

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(
                new CommandDefinition(KuldesLogSql.MaiEgyeztetesekSzama, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
        }
    }

    public async Task EgyeztetestVegrehajtAsync(EgyeztetesDontes.Javitas javitas, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(javitas);

        // Előbb minden váltás paramétere: a tiltott váltás a tranzakció előtt kiderül (BR-53).
        var lepesek = javitas.Valtasok
            .Select(v => (Valtas: v, Parameterek: ValtasParameterek(v, IgazoltMezok(javitas, v))))
            .ToList();

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var tranzakcio = await kapcsolat.BeginTransactionAsync(cancellationToken).ConfigureAwait(false);
            await using (tranzakcio.ConfigureAwait(false))
            {
                // Egy ütközés az egészet visszagörgeti: a lánc vagy egészében javul, vagy sehogy (BR-59).
                foreach (var (valtas, parameterek) in lepesek)
                {
                    await ValtastIrAsync(kapcsolat, tranzakcio, valtas, parameterek, cancellationToken).ConfigureAwait(false);
                }

                await tranzakcio.CommitAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>A tárolt checksum: a NULL és a <c>'null'</c> szöveges alapérték hiányzó érték (R-08, SPEC 8.1).</summary>
    internal static string? ChecksumOlvas(string? tarolt)
    {
        var ertek = tarolt?.TrimEnd();
        return string.IsNullOrEmpty(ertek) || string.Equals(ertek, NullSzoveg, StringComparison.OrdinalIgnoreCase) ? null : ertek;
    }

    private static void ChecksumEllenoriz(string? checksum, string parameterNev)
    {
        if (checksum is not null && string.Equals(checksum.Trim(), NullSzoveg, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("A 'null' szöveg nem írható checksumként (SPEC 8.1).", parameterNev);
        }
    }

    private static DateTime Nap(DateOnly nap) => nap.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);

    private static KuldesLog Modell(Sor sor) => new(
        sor.Id,
        DateOnly.FromDateTime(sor.IdoszakEleje),
        sor.IdoszakVege is { } vege ? DateOnly.FromDateTime(vege) : null,
        sor.KuldesSorszama,
        ChecksumOlvas(sor.Checksum),
        sor.Fajlnev,
        sor.Ures,
        sor.FolyamatStatuszId,
        sor.UzenetAzonosito,
        sor.FeladasAzonosito,
        sor.FeladasIdopontja,
        sor.VarakozasiIdo,
        sor.AdatkorId,
        sor.KuldesIdopontja);

    // R-08: a régi rekordban hiányozhat az IdoszakVege; ilyenkor az időszak egynapos (a validáció csak a sikeres és a
    // függő küldések időszakát használja, ezeknél a worker mindig kitölti).
    private static FeladatKuldes FeladatKuldesModell(FeladatKuldesSor sor)
    {
        var tol = DateOnly.FromDateTime(sor.IdoszakEleje);
        var ig = sor.IdoszakVege is { } vege ? DateOnly.FromDateTime(vege) : tol;
        return new FeladatKuldes(
            sor.KuldesLogId,
            sor.AdatkorId,
            new KuldesiIdoszak(tol, ig < tol ? tol : ig),
            sor.FolyamatStatuszId,
            sor.UzenetAzonosito,
            sor.FeltoltesKozbenMegszakadt);
    }

    // BR-59: az igazolt küldés új UzenetAzonosito-ja, ha volt üres; a meglévő DWH documentId nem íródik felül.
    private static KuldesLogAdatok? IgazoltMezok(EgyeztetesDontes.Javitas javitas, AllapotValtas valtas) =>
        valtas.KuldesLogId == javitas.IgazoltKuldesLogId && javitas.UjUzenetAzonosito is { } azonosito
            ? new KuldesLogAdatok(UzenetAzonosito: azonosito)
            : null;

    // R-08: hiányzó IdoszakVege esetén egynapos időszak; a 'null' szöveges checksum hiányzó érték.
    private static KuldesAllapot EgyeztetesModell(EgyeztetesSor sor)
    {
        var tol = DateOnly.FromDateTime(sor.IdoszakEleje);
        var ig = sor.IdoszakVege is { } vege ? DateOnly.FromDateTime(vege) : tol;
        return new KuldesAllapot(
            sor.KuldesLogId,
            new KuldesiIdoszak(tol, ig < tol ? tol : ig),
            sor.FolyamatStatuszId,
            ChecksumOlvas(sor.Checksum),
            sor.UzenetAzonosito);
    }

    // Az AllapotValtas publikus record, kézzel is összerakható: a repó is ellenőrzi (BR-53).
    private DynamicParameters ValtasParameterek(AllapotValtas valtas, KuldesLogAdatok? mezok)
    {
        if (valtas.RegiStatusz is not { } regi)
        {
            throw new ArgumentException("Régi állapot nélküli váltás a küldés létrehozása (LetrehozAsync).", nameof(valtas));
        }

        if (!AllapotGep.Megengedett(regi, valtas.UjStatusz, valtas.Forras))
        {
            throw new TiltottAllapotValtasException(regi, valtas.UjStatusz, valtas.Forras);
        }

        ChecksumEllenoriz(mezok?.Checksum, nameof(mezok));

        var parameterek = new DynamicParameters();
        parameterek.Add("Id", valtas.KuldesLogId, DbType.Int32);
        parameterek.Add("RegiStatusz", regi, DbType.Int32);
        parameterek.Add("UjStatusz", valtas.UjStatusz, DbType.Int32);
        parameterek.Add("UzenetAzonosito", mezok?.UzenetAzonosito, DbType.AnsiString, size: UzenetAzonositoHossz);
        parameterek.Add(
            "FeladasIdopontja",
            mezok?.FeladasIdopontja is { } feladas ? UzletiNap.HelyiIdopont(feladas, _zona) : null,
            DbType.DateTime);
        parameterek.Add("VarakozasiIdo", mezok?.VarakozasiIdo, DbType.Int32);
        parameterek.Add("Checksum", mezok?.Checksum, DbType.AnsiStringFixedLength, size: ChecksumHossz);
        parameterek.Add("Fajlnev", mezok?.Fajlnev, DbType.AnsiString, size: FajlnevHossz);
        parameterek.Add("Ures", mezok?.Ures, DbType.Boolean);
        return parameterek;
    }

    // Az állapot csak akkor vált, ha még a régi (BR-52); az esemény ugyanabban a tranzakcióban.
    private async Task ValtastIrAsync(
        DbConnection kapcsolat,
        DbTransaction tranzakcio,
        AllapotValtas valtas,
        DynamicParameters parameterek,
        CancellationToken cancellationToken)
    {
        var erintett = await kapcsolat.ExecuteAsync(
            new CommandDefinition(KuldesLogSql.AllapotValtasUpdate, parameterek, tranzakcio, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
        if (erintett != 1)
        {
            throw new AllapotUtkozesException(valtas.KuldesLogId, valtas.RegiStatusz!.Value);
        }

        await EsemenytIrAsync(kapcsolat, tranzakcio, valtas, cancellationToken).ConfigureAwait(false);
    }

    private async Task EsemenytIrAsync(
        DbConnection kapcsolat,
        DbTransaction tranzakcio,
        AllapotValtas valtas,
        CancellationToken cancellationToken)
    {
        var parameterek = new DynamicParameters();
        parameterek.Add("KuldesLogId", valtas.KuldesLogId, DbType.Int32);
        parameterek.Add("Idopont", UzletiNap.HelyiIdopont(valtas.Idopont, _zona), DbType.DateTime2);
        parameterek.Add("RegiStatusz", valtas.RegiStatusz, DbType.Int32);
        parameterek.Add("UjStatusz", valtas.UjStatusz, DbType.Int32);
        parameterek.Add("Uzenet", valtas.EsemenyUzenet, DbType.String, size: AllapotValtas.UzenetMaxHossz);
        parameterek.Add("KuldesFeladatId", valtas.KuldesFeladatId, DbType.Int32);

        await kapcsolat.ExecuteAsync(
            new CommandDefinition(KuldesLogSql.EsemenyBeszur, parameterek, tranzakcio, cancellationToken: cancellationToken))
            .ConfigureAwait(false);
    }

    private async Task<KuldesLog?> EgySorAsync(string sql, DynamicParameters parameterek, CancellationToken cancellationToken)
    {
        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sor = await kapcsolat.QuerySingleOrDefaultAsync<Sor>(
                new CommandDefinition(sql, parameterek, cancellationToken: cancellationToken))
                .ConfigureAwait(false);
            return sor is null ? null : Modell(sor);
        }
    }

    /// <summary>Az egyeztetéshez beolvasott sor.</summary>
    private sealed record EgyeztetesSor(
        int KuldesLogId,
        DateTime IdoszakEleje,
        DateTime? IdoszakVege,
        int FolyamatStatuszId,
        string? Checksum,
        string? UzenetAzonosito);

    /// <summary>A <c>KuldesLog</c> sora, ahogy a Dapper beolvassa (a <c>date</c> oszlop <see cref="DateTime"/>).</summary>
    private sealed record Sor(
        int Id,
        DateTime IdoszakEleje,
        DateTime? IdoszakVege,
        int KuldesSorszama,
        string? Checksum,
        string? Fajlnev,
        bool Ures,
        int FolyamatStatuszId,
        string? UzenetAzonosito,
        string FeladasAzonosito,
        DateTime? FeladasIdopontja,
        int? VarakozasiIdo,
        int AdatkorId,
        DateTime? KuldesIdopontja);

    /// <summary>A feladat-validáció sora (<see cref="KuldesLogSql.FeladatKuldesek"/>).</summary>
    private sealed record FeladatKuldesSor(
        int KuldesLogId,
        int AdatkorId,
        DateTime IdoszakEleje,
        DateTime? IdoszakVege,
        int FolyamatStatuszId,
        string? UzenetAzonosito,
        bool FeltoltesKozbenMegszakadt);
}

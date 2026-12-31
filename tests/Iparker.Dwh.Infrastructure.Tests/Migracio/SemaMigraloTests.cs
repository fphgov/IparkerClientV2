using System.Globalization;
using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Tests.Spec;
using Iparker.Dwh.Infrastructure.Migracio;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging.Abstractions;

namespace Iparker.Dwh.Infrastructure.Tests.Migracio;

/// <summary>
/// A küldési táblák migrációja valós MSSQL-en (D-13, SPEC 8): a migráció előtti éles állapotnak megfelelő szintetikus
/// sémán fut, újrafuttatható, és a <c>FolyamatStatusz</c>, illetve a <c>DwhHibakod</c> tartalma a Core és a katalógus
/// szerinti (BR-50a2, BR-50c).
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class SemaMigraloTests
{
    private const string HibakodKatalogus = "ASP2_DWH_Hibakodok_es_uzenetek_v4.1.xlsx";

    private readonly MsSqlFixture _fixture;

    public SemaMigraloTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public void D13_a_scriptek_sorrendben_a_vart_verzio_az_utolso()
    {
        Assert.Equal(
            [
                "0001_KuldesFeladat.sql",
                "0002_KuldesLogEsemeny.sql",
                "0003_KuldesCsomag.sql",
                "0004_DwhHibanaplo.sql",
                "0005_DwhHibakod.sql",
                "0006_WorkerAllapot.sql",
                "0007_FolyamatStatusz_kiegeszites.sql",
                "0008_DwhHibakod_v4.1.sql",
            ],
            SemaMigralo.Scriptek);
        Assert.Equal("0008_DwhHibakod_v4.1.sql", SemaMigralo.VartVerzio);
    }

    [Fact]
    public async Task D13_migracio_az_eles_allapotu_DB_n_lefut_es_masodszor_nem_valtoztat()
    {
        var db = await _fixture.AlapAdatbazisAsync(Ct);
        var migralo = Migralo(db);

        Assert.Equal(SemaMigralo.Scriptek, await migralo.HianyzoScriptekAsync(Ct));
        Assert.Equal(SemaMigralo.Scriptek, await migralo.MigralAsync(Ct));

        Assert.Empty(await migralo.HianyzoScriptekAsync(Ct));
        Assert.Empty(await migralo.MigralAsync(Ct));
        Assert.Equal(SemaMigralo.Scriptek, await NaplozottScriptekAsync(db));
    }

    [Fact]
    public async Task D13_a_scriptek_ujrafuttathatok_a_naplo_nelkul_is()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var elotte = await TartalomAsync(db);

        await VegrehajtAsync(db, $"DELETE FROM dbo.{SemaMigralo.NaploTabla}");
        Assert.Equal(SemaMigralo.Scriptek, await Migralo(db).MigralAsync(Ct));

        Assert.Equal(elotte, await TartalomAsync(db));
    }

    [Fact]
    public async Task D13_hibas_scriptnel_a_kivetel_megnevezi_a_scriptet()
    {
        // A meglévő 8.1 táblák nélkül az első script FK-ja nem jöhet létre.
        var db = await _fixture.UresAdatbazisAsync(Ct);

        var hiba = await Assert.ThrowsAsync<SemaMigracioException>(() => Migralo(db).MigralAsync(Ct));

        Assert.Equal("0001_KuldesFeladat.sql", hiba.Script);
        Assert.IsType<SqlException>(hiba.InnerException);
    }

    [Fact]
    public async Task BR50a2_a_FolyamatStatusz_kodjai_a_Core_szerintiek_a_meglevok_nem_valtoznak()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var sorok = (await LekerAsync<(int Id, string Megnevezes)>(db, "SELECT Id, Megnevezes FROM dbo.FolyamatStatusz ORDER BY Id"))
            .ToDictionary(s => s.Id, s => s.Megnevezes);

        Assert.Equal(Enumerable.Range(0, 1000).Where(FolyamatStatusz.Ervenyes), sorok.Keys);
        foreach (var (kod, nev) in sorok)
        {
            var elvart = KuldesTesztSema.MeglevoStatuszok.Contains(kod)
                ? KuldesTesztSema.MeglevoNev(kod)
                : kod switch
                {
                    FolyamatStatusz.Megszakadt => "Megszakadt",
                    FolyamatStatusz.Elvetve => "Kézzel elvetve",
                    FolyamatStatusz.Bizonytalan => "Bizonytalan kimenetel",
                    FolyamatStatusz.Ismeretlen => "Ismeretlen DWH státusz",
                    _ => string.Create(CultureInfo.InvariantCulture, $"DWH ellenőrzési hiba ({kod})"),
                };
            Assert.Equal(elvart, nev);
        }
    }

    [Fact]
    public async Task BR50c_a_DwhHibakod_a_katalogus_v41_szerint()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var tenyleges = await LekerAsync<HibakodSor>(
            db,
            "SELECT Program, Kod, UzenetMinta, Jelentes, Tipus, HibaVagyFigyelmeztetes, UjrakezdesiPont, JavasoltTeendo FROM dbo.DwhHibakod ORDER BY Id");

        Assert.Equal(KatalogusSorok(), tenyleges);
    }

    [Fact]
    public async Task KuldesFeladat_a_CHECK_a_Core_ertekeit_elfogadja_a_tobbit_elutasitja()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        string[] allapotok =
            [FeladatAllapot.Varakozik, FeladatAllapot.Fut, FeladatAllapot.Kesz, FeladatAllapot.Hibas, FeladatAllapot.Visszavonva];

        foreach (var tipus in Enum.GetNames<FeladatTipus>())
        {
            await FeladatotBeszurAsync(db, tipus, nameof(FeladatForras.Kezi), FeladatAllapot.Varakozik);
        }

        foreach (var forras in Enum.GetNames<FeladatForras>())
        {
            await FeladatotBeszurAsync(db, nameof(FeladatTipus.DryRun), forras, FeladatAllapot.Varakozik);
        }

        foreach (var allapot in allapotok)
        {
            await FeladatotBeszurAsync(db, nameof(FeladatTipus.DryRun), nameof(FeladatForras.Kezi), allapot);
        }

        await KenyszerHibaAsync(() => FeladatotBeszurAsync(db, "Ismeretlen", nameof(FeladatForras.Kezi), FeladatAllapot.Varakozik));
        await KenyszerHibaAsync(() => FeladatotBeszurAsync(db, nameof(FeladatTipus.DryRun), "Webes", FeladatAllapot.Varakozik));
        await KenyszerHibaAsync(() => FeladatotBeszurAsync(db, nameof(FeladatTipus.DryRun), nameof(FeladatForras.Kezi), "Torolve"));
    }

    [Fact]
    public async Task Az_uj_tablak_idegen_kulcsai_es_indexei_megvannak()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        var kulcsok = await LekerAsync<string>(db, "SELECT name FROM sys.foreign_keys ORDER BY name");
        Assert.Superset(
            new HashSet<string>(StringComparer.Ordinal)
            {
                "FK_KuldesFeladat_AdatkorTipus", "FK_KuldesFeladat_KuldesLog", "FK_KuldesLogEsemeny_KuldesLog",
                "FK_KuldesLogEsemeny_KuldesFeladat", "FK_KuldesCsomag_KuldesLog", "FK_KuldesCsomag_KuldesFeladat",
                "FK_DwhHibanaplo_KuldesLog",
            },
            kulcsok.ToHashSet(StringComparer.Ordinal));

        var indexek = await LekerAsync<string>(db, "SELECT name FROM sys.indexes WHERE name LIKE 'IX[_]%'");
        Assert.Superset(
            new HashSet<string>(StringComparer.Ordinal)
            {
                "IX_KuldesFeladat_Allapot_KeresIdopontja", "IX_KuldesLogEsemeny_KuldesLogId", "IX_KuldesCsomag_Letrehozva", "IX_DwhHibakod_Kod",
            },
            indexek.ToHashSet(StringComparer.Ordinal));

        // Nem létező küldéshez esemény nem írható.
        await KenyszerHibaAsync(() => VegrehajtAsync(
            db,
            "INSERT INTO dbo.KuldesLogEsemeny (KuldesLogId, Idopont, UjStatusz) VALUES (424242, SYSDATETIME(), 1)"));
    }

    private static SemaMigralo Migralo(string db) => new(db, NullLogger<SemaMigralo>.Instance);

    // A katalógus sorai a SPEC 8.2 szerint: a kód nélküli („Nincs hibakód”) sorok kódja NULL; az újrakezdési pont a Core
    // szerint (BR-64a), a kód nélküli DWHFileService felhasználói faultoké a SoapFault (BR-60a).
    private static List<HibakodSor> KatalogusSorok() =>
    [
        .. XlsxOlvaso.Lap(Path.Combine(AppContext.BaseDirectory, "spec", HibakodKatalogus), "Hibakódok")
            .Skip(1)
            .Select(s =>
            {
                var program = s["A"].Trim();
                int? kod = int.TryParse(s.GetValueOrDefault("B"), CultureInfo.InvariantCulture, out var k) ? k : null;
                var tipus = s["E"].Trim();
                var pont = kod is { } kk
                    ? UjrakezdesiPontok.Kodhoz(kk)
                    : program == "DWHFileService" && tipus == "F" ? UjrakezdesiPontok.SoapFault : (UjrakezdesiPont?)null;
                return new HibakodSor(
                    program,
                    kod,
                    s.GetValueOrDefault("C", string.Empty).Trim(),
                    s.GetValueOrDefault("D", string.Empty).Trim(),
                    tipus,
                    s.GetValueOrDefault("F")?.Trim(),
                    pont?.ToString(),
                    null);
            }),
    ];

    private static async Task<IReadOnlyList<string>> NaplozottScriptekAsync(string db) =>
        [.. (await LekerAsync<string>(db, $"SELECT ScriptName FROM dbo.{SemaMigralo.NaploTabla} ORDER BY ScriptName")).Select(n => n.Replace("Iparker.Dwh.Migracio.", string.Empty, StringComparison.Ordinal))];

    // A migráció által érintett tartalom: a FolyamatStatusz és a DwhHibakod sorai, és a 8.2 táblák listája.
    private static async Task<string> TartalomAsync(string db)
    {
        var statuszok = await LekerAsync<string>(db, "SELECT CONCAT(Id, '=', Megnevezes) FROM dbo.FolyamatStatusz ORDER BY Id");
        var hibakodok = await LekerAsync<string>(db, "SELECT CONCAT(Id, '|', Program, '|', Kod, '|', UzenetMinta, '|', UjrakezdesiPont) FROM dbo.DwhHibakod ORDER BY Id");
        var tablak = await LekerAsync<string>(db, "SELECT name FROM sys.tables WHERE name <> 'DwhMigracioNaplo' ORDER BY name");
        return string.Join('\n', statuszok.Concat(hibakodok).Concat(tablak));
    }

    private static Task FeladatotBeszurAsync(string db, string tipus, string forras, string allapot) =>
        VegrehajtAsync(
            db,
            "INSERT INTO dbo.KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) VALUES (@Tipus, @Forras, @Allapot, SYSDATETIME())",
            new { Tipus = tipus, Forras = forras, Allapot = allapot });

    private static async Task KenyszerHibaAsync(Func<Task> muvelet)
    {
        var hiba = await Assert.ThrowsAsync<SqlException>(muvelet);

        // 547: a CHECK vagy az idegen kulcs megsértése.
        Assert.Equal(547, hiba.Number);
    }

    private static async Task VegrehajtAsync(string db, string sql, object? parameterek = null)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat)
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(sql, parameterek, cancellationToken: Ct));
        }
    }

    private static async Task<List<T>> LekerAsync<T>(string db, string sql)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat)
        {
            return [.. await kapcsolat.QueryAsync<T>(new CommandDefinition(sql, cancellationToken: Ct))];
        }
    }

    private sealed record HibakodSor(
        string Program,
        int? Kod,
        string UzenetMinta,
        string Jelentes,
        string Tipus,
        string? HibaVagyFigyelmeztetes,
        string? UjrakezdesiPont,
        string? JavasoltTeendo);
}

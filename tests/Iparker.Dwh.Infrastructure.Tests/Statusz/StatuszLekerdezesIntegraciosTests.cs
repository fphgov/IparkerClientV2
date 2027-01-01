using System.Text;
using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Statusz;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Infrastructure.Tests.Statusz;

/// <summary>
/// Az esti státuszlekérdezés (FR-03, FR-04) valós MSSQL-en, fake DWH-val: állapotváltás és esemény, a hibanapló a
/// <c>DwhHibanaplo</c>-ban és az <c>ERRORS</c>-ban, helyi időbélyeggel.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class StatuszLekerdezesIntegraciosTests
{
    private const int Szallas = 3;
    private const int Uzlet = 6;

    // 2027-01-01 19:00 UTC = 20:00 Budapest.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 19, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    private readonly MsSqlFixture _fixture;
    private readonly KamuDwh _dwh = new();

    public StatuszLekerdezesIntegraciosTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FR03_FR04_a_hibas_statusz_valtast_esemenyt_hibanaplot_es_ERRORS_sort_ir()
    {
        const string Naplo = "szállás_20261231|20|hibás oszlopszám\n";
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatotLetrehozAsync(db);
        var id = await KuldestLetrehozAsync(db, Szallas, Feltoltve, "DOC-10");
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("210: A csomag hibas"));
        _dwh.Hibanaplo = new HibanaploValasz.Megjott("hiba_DOC-10.csv", Encoding.UTF8.GetBytes(Naplo));

        var eredmenyek = await Lekerdezes(db).FuggoketAsync(null, feladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.DwhHiba, HibanaploKimenet.Mentve), (Assert.Single(eredmenyek).Kimenet, eredmenyek[0].Hibanaplo));
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            Assert.Equal(CsomagHibas, await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT FolyamatStatuszId FROM KuldesLog WHERE Id = @id", new { id }, cancellationToken: Ct)));

            var esemeny = await kapcsolat.QuerySingleAsync<(int? RegiStatusz, int UjStatusz, string Uzenet, int KuldesFeladatId)>(new CommandDefinition(
                "SELECT RegiStatusz, UjStatusz, Uzenet, KuldesFeladatId FROM KuldesLogEsemeny WHERE KuldesLogId = @id",
                new { id },
                cancellationToken: Ct));
            Assert.Equal((Feltoltve, CsomagHibas, "[StatuszLekerdezes] DWH-státusz: 210: A csomag hibas", feladatId), (esemeny.RegiStatusz, esemeny.UjStatusz, esemeny.Uzenet, esemeny.KuldesFeladatId));

            var naplo = await kapcsolat.QuerySingleAsync<(int KuldesLogId, string Fajlnev, string Tartalom, DateTime Letoltve)>(new CommandDefinition(
                "SELECT KuldesLogId, Fajlnev, Tartalom, Letoltve FROM DwhHibanaplo",
                cancellationToken: Ct));
            Assert.Equal((id, "hiba_DOC-10.csv", Naplo, new DateTime(2027, 1, 1, 20, 0, 0)), naplo);

            var hiba = await kapcsolat.QuerySingleAsync<(string MsgData, string ExceptionList, int KuldesLogId)>(new CommandDefinition(
                "SELECT MSGDATA, EXCEPTIONLIST, KuldesLogId FROM ERRORS",
                cancellationToken: Ct));
            Assert.Equal((StatuszLekerdezes.HibanaploMsgData, "hiba_DOC-10.csv: " + Naplo, id), hiba);
        }
    }

    [Fact]
    public async Task FR03_BR53_a_nem_fuggo_kuldest_kihagyja_az_ismetelt_0_esemenyt_nem_ir()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatotLetrehozAsync(db);
        await KuldestLetrehozAsync(db, Szallas, Sikeres, "DOC-1");
        var fuggo = await KuldestLetrehozAsync(db, Uzlet, Feldolgozas, "DOC-2");
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("0"));

        var eredmenyek = await Lekerdezes(db).FuggoketAsync(null, feladatId, Ct);

        Assert.Equal((fuggo, StatuszLekerdezesKimenet.Fuggo), (Assert.Single(eredmenyek).KuldesLogId, eredmenyek[0].Kimenet));
        Assert.Equal(["DOC-2"], _dwh.DocumentIdk);
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            Assert.Equal(0, await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT COUNT(*) FROM KuldesLogEsemeny", cancellationToken: Ct)));
        }
    }

    [Fact]
    public async Task FR10_egy_megadott_kuldes_lekerdezese_csak_azt_kerdezi_es_valt()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatotLetrehozAsync(db);
        await KuldestLetrehozAsync(db, Szallas, Feltoltve, "DOC-1");
        var kert = await KuldestLetrehozAsync(db, Szallas, Feldolgozas, "DOC-2");
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("50"));

        var eredmeny = await Lekerdezes(db).EgyetAsync(kert, Szallas, feladatId, Ct);

        Assert.Equal((kert, StatuszLekerdezesKimenet.Lezarult, Sikeres), (eredmeny!.KuldesLogId, eredmeny.Kimenet, eredmeny.UjStatusz));
        Assert.Equal(["DOC-2"], _dwh.DocumentIdk);
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var esemeny = await kapcsolat.QuerySingleAsync<(int KuldesLogId, int UjStatusz, int KuldesFeladatId)>(new CommandDefinition(
                "SELECT KuldesLogId, UjStatusz, KuldesFeladatId FROM KuldesLogEsemeny",
                cancellationToken: Ct));
            Assert.Equal((kert, Sikeres, feladatId), esemeny);
        }
    }

    [Fact]
    public async Task FR10_a_nem_fuggo_vagy_mas_adatkoru_kuldesre_nincs_lekerdezes()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatotLetrehozAsync(db);
        var sikeres = await KuldestLetrehozAsync(db, Szallas, Sikeres, "DOC-1");
        var uzlet = await KuldestLetrehozAsync(db, Uzlet, Feltoltve, "DOC-2");

        Assert.Null(await Lekerdezes(db).EgyetAsync(sikeres, Szallas, feladatId, Ct));
        Assert.Null(await Lekerdezes(db).EgyetAsync(uzlet, Szallas, feladatId, Ct));
        Assert.Null(await Lekerdezes(db).EgyetAsync(999, null, feladatId, Ct));
        Assert.Empty(_dwh.DocumentIdk);
    }

    private static async Task<int> KuldestLetrehozAsync(string db, int adatkor, int statusz, string documentId)
    {
        await TesztSorok.BeszurAsync(
            db,
            "KuldesLog",
            new Dictionary<string, object?>
            {
                ["IdoszakEleje"] = new DateTime(2026, 12, 31),
                ["IdoszakVege"] = new DateTime(2026, 12, 31),
                ["KuldesSorszama"] = 0,
                ["Checksum"] = null,
                ["FolyamatStatuszId"] = statusz,
                ["UzenetAzonosito"] = documentId,
                ["FeladasAzonosito"] = Guid.NewGuid().ToString("D"),
                ["AdatkorId"] = adatkor,
            },
            Ct);

        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT MAX(Id) FROM KuldesLog", cancellationToken: Ct));
        }
    }

    private static async Task<int> FeladatotLetrehozAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id VALUES ('StatuszLekerdezes', 'Utemezett', 'Fut', SYSDATETIME())",
                cancellationToken: Ct));
        }
    }

    private StatuszLekerdezes Lekerdezes(string db)
    {
        var ido = new RogzitettIdo(_most);
        var kapcsolat = new SqlDbKapcsolatGyar(db);
        var repo = new SqlKuldesLogRepository(kapcsolat, new AllapotGep(ido), ido, _zona);
        var hibaNaplo = new SqlHibaNaplo(kapcsolat, ido, _zona);
        return new StatuszLekerdezes(
            repo,
            _dwh,
            new SqlDwhHibanaploRepository(kapcsolat, ido, _zona),
            hibaNaplo,
            new FeltoltesUjraprobalas(1, TimeSpan.FromSeconds(30)),
            new AutomatikusEgyeztetes(repo, new EgyeztetesSzabaly(new AllapotGep(ido)), hibaNaplo, ido, _zona),
            ido);
    }

    private sealed class KamuDwh : IDwhStatusz
    {
        public Queue<StatuszValasz> Statuszok { get; } = new();

        public List<string> DocumentIdk { get; } = [];

        public HibanaploValasz Hibanaplo { get; set; } =
            new HibanaploValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.Egyeb, null, "nem várt hívás"));

        public Task<StatuszValasz> StatuszAsync(string documentId, CancellationToken cancellationToken)
        {
            DocumentIdk.Add(documentId);
            return Task.FromResult(Statuszok.Dequeue());
        }

        public Task<HibanaploValasz> HibanaploAsync(string documentId, CancellationToken cancellationToken) =>
            Task.FromResult(Hibanaplo);
    }
}

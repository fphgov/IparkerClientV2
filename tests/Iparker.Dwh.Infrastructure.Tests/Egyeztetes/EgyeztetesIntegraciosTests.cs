using System.Text;
using Dapper;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Csomag;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Iparker.Dwh.Infrastructure.Feladat;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Levalogatas;
using Iparker.Dwh.Infrastructure.Statusz;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Infrastructure.Tests.Egyeztetes;

/// <summary>
/// Az automatikus egyeztetés (FR-08, 6.9a) valós MSSQL-en: a napi korlát számolása az eseménynaplóból (BR-59b), a javítás
/// egy tranzakcióban (BR-52, BR-59), és a BR-59c regressziós eset végig, fake DWH-val. A checksumok és a hibanapló
/// szintetikusak.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class EgyeztetesIntegraciosTests : IDisposable
{
    private const int Szallas = KuldesTesztSema.Szallas;
    private const int Uzlet = KuldesTesztSema.Uzlet;
    private const string C10143 = "10143aaaaaaaaaaaaaaaaaaaaaaaaaaa";
    private const string C10144 = "10144bbbbbbbbbbbbbbbbbbbbbbbbbbb";
    private const string C10145 = "10145ccccccccccccccccccccccccccc";
    private const string C10146 = "10146ddddddddddddddddddddddddddd";
    private const string Naplo203 =
        "iparker_szallas_735638_735638_20261210_20261212|203|Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)\n";

    // 2026-12-14 01:30 UTC = 02:30 Budapest: a napi küldés ideje, tegnap = 2026-12-13.
    private static readonly DateTimeOffset _most = new(2026, 12, 14, 1, 30, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    private readonly MsSqlFixture _fixture;
    private readonly RogzitettIdo _ido = new(_most);
    private readonly HttpClient _httpClient = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly KamuDwh _dwh = new();
    private readonly KamuFeltolto _feltolto = new();

    public EgyeztetesIntegraciosTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _httpClient.Dispose();

    [Fact]
    public async Task BR59c_regresszio_a_10144_10145_eset_vegigfut_fake_DWH_val_a_napi_kuldes_1212_tol_folytatodik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await RegresszioSeedAsync(db);
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("203: Hibas ido intervallum"));
        _dwh.Hibanaplo = new HibanaploValasz.Megjott("hiba_DOC-10145.csv", Encoding.UTF8.GetBytes(Naplo203));

        var eredmeny = await Folyamat(db).NapiAsync(AdatkorLeirok.Szallas, feladatId, Ct);

        // BR-51: a függő 10145 státuszát lekérdezte, a 203 alapján egyeztetett (BR-58/3, BR-59).
        var statusz = Assert.Single(eredmeny.Statuszok!);
        Assert.Equal((10145, HibasIdoIntervallum), (statusz.KuldesLogId, statusz.UjStatusz));
        Assert.Equal(EgyeztetesKimenet.Javitva, statusz.Egyeztetes!.Kimenet);

        var kuldesek = await KuldesekAsync(db);
        Assert.Equal((Sikeres, "DWH203-10144"), (kuldesek[10144].FolyamatStatuszId, kuldesek[10144].UzenetAzonosito));
        Assert.Equal((Elvetve, "DOC-10145"), (kuldesek[10145].FolyamatStatuszId, kuldesek[10145].UzenetAzonosito));
        Assert.Equal((Sikeres, C10146), (kuldesek[10146].FolyamatStatuszId, kuldesek[10146].Checksum));

        // A lánc B + 1-től, a napi küldés végzi (BR-10, D-17); üres csomag: a checksum az igazolt 10144-é (BR-59a, BR-22).
        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        var uj = kuldesek[eredmeny.KuldesLogId!.Value];
        Assert.Equal((new DateTime(2026, 12, 12), new DateTime(2026, 12, 13), Feltoltve), (uj.IdoszakEleje, uj.IdoszakVege, uj.FolyamatStatuszId));
        Assert.Equal(C10144, uj.Checksum);
        Assert.Equal("iparker_szallas_735638_735638_20261212_20261213.tar.gz", Assert.Single(_feltolto.Hivasok).FajlNev);

        // BR-52, BR-59b: minden lépés eseményt ír, egyeztetés forrással és a DWH üzenetével.
        var esemenyek = await EsemenyekAsync(db);
        Assert.Equal(
            [(10145, Feltoltve, HibasIdoIntervallum), (10144, SikertelenFeltoltes, Sikeres), (10145, HibasIdoIntervallum, Elvetve)],
            esemenyek.Where(e => e.KuldesLogId is 10144 or 10145).Select(e => (e.KuldesLogId, e.RegiStatusz!.Value, e.UjStatusz)));
        var igazolas = esemenyek.Single(e => e.KuldesLogId == 10144);
        Assert.StartsWith("[Egyeztetes] DWH által igazolt [20261210 - 20261211], forrás: Hibauzenet203.", igazolas.Uzenet, StringComparison.Ordinal);
        Assert.Contains("(20261210 - 20261211)", igazolas.Uzenet, StringComparison.Ordinal);
        Assert.All(esemenyek, e => Assert.Equal(feladatId, e.KuldesFeladatId));

        // Javított egyeztetésnél egyeztetési ERRORS sor nincs; a hibanapló a régi kliens szerint bekerül (FR-04).
        Assert.Equal([StatuszLekerdezes.HibanaploMsgData], await HibaMsgDataAsync(db));

        // BR-59b: a javítás a mai napi korlátba számít.
        Assert.Equal(1, await Repo(db).MaiEgyeztetesekSzamaAsync(Szallas, new DateOnly(2026, 12, 14), Ct));
    }

    [Fact]
    public async Task BR59c_BR59d_a_2026_12_18_i_kezi_javitas_LancIgazitas_muvelettel_elonezet_nem_ir_a_folytatas_1212_tol()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await RegresszioSeedAsync(db);

        // A 2026-12-18-i állapot: a 10145 státuszlekérdezése után 203 (BR-59c); az automatikus egyeztetés nem rendezte.
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition("UPDATE KuldesLog SET FolyamatStatuszId = 203 WHERE Id = 10145", cancellationToken: Ct));
        }

        const string Parameterek = """{"Tol":"2026-12-10","Ig":"2026-12-11","DwhForras":"SupportKozles"}""";
        const string Indoklas = "DWH support: a 10144 megérkezett.";
        var feladatok = new SqlKuldesFeladatRepository(new SqlDbKapcsolatGyar(db), _ido, _zona);
        var igazitas = new KeziLancIgazitas(Repo(db), feladatok, new EgyeztetesSzabaly(new AllapotGep(_ido)), new SqlHibaNaplo(new SqlDbKapcsolatGyar(db), _ido, _zona));

        // Előnézet: semmi nem változik (BR-59d).
        var elotte = await KuldesekAsync(db);
        var elonezetId = await LancIgazitasFeladatAsync(db, Parameterek, Indoklas);
        var elonezet = await igazitas.VegrehajtAsync(LancIgazitasFeladat(elonezetId, Indoklas, null), Ct);
        Assert.Equal(LancIgazitasKimenet.Elonezet, elonezet.Kimenet);
        Assert.True(await feladatok.LezarAsync(elonezetId, elonezet.Lezaras(), Ct));
        Assert.Equal(elotte, await KuldesekAsync(db));
        Assert.Empty(await EsemenyekAsync(db));
        Assert.Empty(await HibaMsgDataAsync(db));

        // A tárolt előnézet visszaolvasható, az ujjlenyomattal.
        var tarolt = await feladatok.LekerAsync(elonezetId, Ct);
        Assert.Equal(
            (nameof(FeladatTipus.LancIgazitas), (int?)Szallas, Parameterek, FeladatAllapot.Kesz),
            (tarolt!.Tipus, tarolt.AdatkorId, tarolt.Parameterek, tarolt.Allapot));
        Assert.NotNull(KuldesLogUjjlenyomat.Kiolvas(tarolt.EredmenyUzenet));
        Assert.Null(await feladatok.LekerAsync(elonezetId + 1000, Ct));

        // Végrehajtás a jóváhagyott előnézetre.
        var vegrehajtasId = await LancIgazitasFeladatAsync(db, Parameterek.Replace("}", ",\"ElonezetFeladatId\":" + elonezetId + "}", StringComparison.Ordinal), Indoklas);
        var vegrehajtas = await igazitas.VegrehajtAsync(LancIgazitasFeladat(vegrehajtasId, Indoklas, elonezetId), Ct);
        Assert.Equal(LancIgazitasKimenet.Vegrehajtva, vegrehajtas.Kimenet);

        var kuldesek = await KuldesekAsync(db);
        Assert.Equal((Sikeres, "KEZI-10144-DWH203", C10144), (kuldesek[10144].FolyamatStatuszId, kuldesek[10144].UzenetAzonosito, kuldesek[10144].Checksum));
        Assert.Equal((Elvetve, "DOC-10145"), (kuldesek[10145].FolyamatStatuszId, kuldesek[10145].UzenetAzonosito));
        var esemenyek = await EsemenyekAsync(db);
        Assert.Equal(
            [(10144, SikertelenFeltoltes, Sikeres), (10145, HibasIdoIntervallum, Elvetve)],
            esemenyek.Select(e => (e.KuldesLogId, e.RegiStatusz!.Value, e.UjStatusz)));
        Assert.All(esemenyek, e => Assert.Equal(vegrehajtasId, e.KuldesFeladatId));
        Assert.All(esemenyek, e => Assert.Contains("Indoklás: " + Indoklas, e.Uzenet, StringComparison.Ordinal));
        Assert.StartsWith("[LancIgazitas] DWH által igazolt (kézi) [20261210 - 20261211], forrás: SupportKozles.", esemenyek[0].Uzenet, StringComparison.Ordinal);
        Assert.Equal([KeziLancIgazitas.HibaMsgData], await HibaMsgDataAsync(db));

        // A lánc-igazítás a napi korlátba nem számít (BR-59b); ugyanaz az előnézet másodszor nem hajtható végre.
        Assert.Equal(0, await Repo(db).MaiEgyeztetesekSzamaAsync(Szallas, new DateOnly(2026, 12, 14), Ct));
        var masodik = await igazitas.VegrehajtAsync(LancIgazitasFeladat(vegrehajtasId + 1, Indoklas, elonezetId), Ct);
        Assert.Equal(LancIgazitasKimenet.ElavultElonezet, masodik.Kimenet);

        // A folytatás a következő küldés (D-17): 2026-12-12-től, az igazolt 10144 checksumjára (BR-59a, BR-59c).
        var napi = await Folyamat(db).NapiAsync(AdatkorLeirok.Szallas, vegrehajtasId, Ct);
        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, napi.Kimenet);
        var uj = (await KuldesekAsync(db))[napi.KuldesLogId!.Value];
        Assert.Equal((new DateTime(2026, 12, 12), C10144), (uj.IdoszakEleje, uj.Checksum));
        Assert.Equal("iparker_szallas_735638_735638_20261212_20261213.tar.gz", Assert.Single(_feltolto.Hivasok).FajlNev);
    }

    [Fact]
    public async Task BR59b_a_korlat_eleresekor_nem_javit_ERRORS_jelzi_a_napi_kuldes_a_BR12_szerint_megy()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await RegresszioSeedAsync(db);
        await EsemenytAsync(db, 10143, SikertelenFeltoltes, Sikeres, "[Egyeztetes] korábbi", new DateTime(2026, 12, 14, 0, 0, 0));
        await EsemenytAsync(db, 10143, SikertelenFeltoltes, Sikeres, "[Egyeztetes] korábbi", new DateTime(2026, 12, 14, 1, 0, 0));
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("203"));
        _dwh.Hibanaplo = new HibanaploValasz.Megjott("h.csv", Encoding.UTF8.GetBytes(Naplo203));

        var eredmeny = await Folyamat(db).NapiAsync(AdatkorLeirok.Szallas, feladatId, Ct);

        var egyeztetes = Assert.Single(eredmeny.Statuszok!).Egyeztetes!;
        Assert.Equal((EgyeztetesKimenet.Blokkolt, (BlokkolasOka?)BlokkolasOka.NapiKorlatElerve), (egyeztetes.Kimenet, egyeztetes.Ok));
        var kuldesek = await KuldesekAsync(db);
        Assert.Equal((SikertelenFeltoltes, HibasIdoIntervallum), (kuldesek[10144].FolyamatStatuszId, kuldesek[10145].FolyamatStatuszId));
        Assert.Contains(AutomatikusEgyeztetes.HibaMsgData, await HibaMsgDataAsync(db));

        // Pontosítás 0.25: a blokkolt egyeztetés nem állítja meg a napi küldést; a BR-12 szerint újra az utolsó sikeres
        // utáni időszak megy, a korlát másnap újraindul.
        Assert.Equal("iparker_szallas_735638_735638_20261210_20261213.tar.gz", Assert.Single(_feltolto.Hivasok).FajlNev);
    }

    [Fact]
    public async Task BR59b_a_napi_szamlalo_a_helyi_nap_hataraira_adatkorre_es_a_javito_egyeztetesre_szur()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var sz = await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 11, Sikeres, C10144);
        var uz = await KuldestAsync(db, Uzlet, 2026, 12, 10, 2026, 12, 11, Sikeres, C10146);

        // Számít: a nap eleje és vége előtti utolsó tick.
        await EsemenytAsync(db, sz, SikertelenFeltoltes, Sikeres, "[Egyeztetes] a", new DateTime(2026, 12, 14, 0, 0, 0));
        await EsemenytAsync(db, sz, Bizonytalan, Sikeres, "[Egyeztetes] b", new DateTime(2026, 12, 14, 23, 59, 59, 997));

        // Nem számít: előző és következő nap, másik adatkör, nem 50-re váltó egyeztetés, más forrás.
        await EsemenytAsync(db, sz, SikertelenFeltoltes, Sikeres, "[Egyeztetes] c", new DateTime(2026, 12, 13, 23, 59, 59, 997));
        await EsemenytAsync(db, sz, SikertelenFeltoltes, Sikeres, "[Egyeztetes] d", new DateTime(2026, 12, 15, 0, 0, 0));
        await EsemenytAsync(db, uz, SikertelenFeltoltes, Sikeres, "[Egyeztetes] e", new DateTime(2026, 12, 14, 10, 0, 0));
        await EsemenytAsync(db, sz, Bizonytalan, Elvetve, "[Egyeztetes] f", new DateTime(2026, 12, 14, 10, 0, 0));
        await EsemenytAsync(db, sz, Bizonytalan, Feltoltve, "[Egyeztetes] g", new DateTime(2026, 12, 14, 10, 0, 0));
        await EsemenytAsync(db, sz, SikertelenFeltoltes, Sikeres, "[LancIgazitas] h", new DateTime(2026, 12, 14, 10, 0, 0));
        await EsemenytAsync(db, sz, Feltoltve, Sikeres, "[StatuszLekerdezes] Egyeztetes", new DateTime(2026, 12, 14, 10, 0, 0));
        await EsemenytAsync(db, sz, Feltoltve, Sikeres, "xEgyeztetes] i", new DateTime(2026, 12, 14, 10, 0, 0));

        Assert.Equal(2, await Repo(db).MaiEgyeztetesekSzamaAsync(Szallas, new DateOnly(2026, 12, 14), Ct));
        Assert.Equal(1, await Repo(db).MaiEgyeztetesekSzamaAsync(Uzlet, new DateOnly(2026, 12, 14), Ct));
    }

    [Fact]
    public async Task EgyeztetesKuldesek_az_adatkor_kuldesei_a_hianyzo_checksum_es_idoszakvege_a_regi_rekord_szerint()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var a = await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 11, Sikeres, C10144, "DOC-1");
        var b = await KuldestAsync(db, Szallas, 2026, 12, 12, null, null, null, SikertelenFeltoltes, "null");
        await KuldestAsync(db, Uzlet, 2026, 12, 10, 2026, 12, 11, Sikeres, C10146);

        var kuldesek = await Repo(db).EgyeztetesKuldesekAsync(Szallas, Ct);

        Assert.Equal(
            [
                new KuldesAllapot(a, new KuldesiIdoszak(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11)), Sikeres, C10144, "DOC-1"),
                new KuldesAllapot(b, new KuldesiIdoszak(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 12)), SikertelenFeltoltes, null, null),
            ],
            kuldesek);
    }

    [Fact]
    public async Task BR52_BR59_ha_egy_kuldes_kozben_megvaltozott_a_javitas_egesze_visszagorgetodik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var igazolt = await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 11, SikertelenFeltoltes, C10144);
        var elvetendo = await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 12, HibasIdoIntervallum, C10145, "DOC-2");
        var gep = new AllapotGep(_ido);

        // A döntés 210-et látott, a DB-ben közben 203 lett: a második lépés ütközik.
        var javitas = new EgyeztetesDontes.Javitas(
            [
                gep.Valt(igazolt, SikertelenFeltoltes, Sikeres, ValtasForrasa.Egyeztetes, "igazolt")!,
                gep.Valt(elvetendo, CsomagHibas, Elvetve, ValtasForrasa.Egyeztetes, "elvetve")!,
            ],
            igazolt,
            "DWH203-" + igazolt,
            C10144,
            new DateOnly(2026, 12, 12));

        await Assert.ThrowsAsync<AllapotUtkozesException>(() => Repo(db).EgyeztetestVegrehajtAsync(javitas, Ct));

        var kuldesek = await KuldesekAsync(db);
        Assert.Equal((SikertelenFeltoltes, null), (kuldesek[igazolt].FolyamatStatuszId, kuldesek[igazolt].UzenetAzonosito));
        Assert.Equal(HibasIdoIntervallum, kuldesek[elvetendo].FolyamatStatuszId);
        Assert.Empty(await EsemenyekAsync(db));
    }

    [Fact]
    public async Task BR59_a_meglevo_documentId_nem_irodik_felul()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var igazolt = await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 11, Bizonytalan, C10144, "DOC-9");
        var javitas = new EgyeztetesDontes.Javitas(
            [new AllapotGep(_ido).Valt(igazolt, Bizonytalan, Sikeres, ValtasForrasa.Egyeztetes, "igazolt")!],
            igazolt,
            null,
            C10144,
            new DateOnly(2026, 12, 12));

        await Repo(db).EgyeztetestVegrehajtAsync(javitas, Ct);

        Assert.Equal((Sikeres, "DOC-9"), ((await KuldesekAsync(db))[igazolt].FolyamatStatuszId, (await KuldesekAsync(db))[igazolt].UzenetAzonosito));
        Assert.Single(await EsemenyekAsync(db));
    }

    // A 2026-12-i incidens állapota a 10145 státuszlekérdezése előtt (BR-59c), szintetikus checksumokkal; az üzletben a
    // 10146 üres csomag (ellenőrizve 2027-01-01).
    private static async Task RegresszioSeedAsync(string db)
    {
        await IdentitastAllitAsync(db, 10143);
        await KuldestAsync(db, Szallas, 2026, 12, 8, 2026, 12, 9, Sikeres, C10143, "DOC-10143");
        await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 11, SikertelenFeltoltes, C10144);
        await KuldestAsync(db, Szallas, 2026, 12, 10, 2026, 12, 12, Feltoltve, C10145, "DOC-10145");
        await KuldestAsync(db, Uzlet, 2026, 12, 10, 2026, 12, 13, Sikeres, C10146, "DOC-10146", ures: true);
    }

    // Az új (még sort nem kapott) táblán a RESEED értéke maga az első azonosító.
    private static async Task IdentitastAllitAsync(string db, int elso)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition("DBCC CHECKIDENT ('KuldesLog', RESEED, @elso)", new { elso }, cancellationToken: Ct));
        }
    }

    private static async Task<int> KuldestAsync(
        string db,
        int adatkor,
        int ev1,
        int ho1,
        int nap1,
        int? ev2,
        int? ho2,
        int? nap2,
        int statusz,
        string checksum,
        string? documentId = null,
        bool ures = false)
    {
        await TesztSorok.BeszurAsync(
            db,
            "KuldesLog",
            new Dictionary<string, object?>
            {
                ["IdoszakEleje"] = new DateTime(ev1, ho1, nap1),
                ["IdoszakVege"] = ev2 is null ? null : new DateTime(ev2.Value, ho2!.Value, nap2!.Value),
                ["KuldesSorszama"] = 0,
                ["Checksum"] = checksum,
                ["Ures"] = ures,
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

    private static Task EsemenytAsync(string db, int kuldesLogId, int regi, int uj, string uzenet, DateTime idopont) =>
        TesztSorok.BeszurAsync(
            db,
            "KuldesLogEsemeny",
            new Dictionary<string, object?>
            {
                ["KuldesLogId"] = kuldesLogId,
                ["Idopont"] = idopont,
                ["RegiStatusz"] = regi,
                ["UjStatusz"] = uj,
                ["Uzenet"] = uzenet,
            },
            Ct);

    private static async Task<int> FeladatAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id VALUES ('NapiKuldes', 'Utemezett', 'Fut', SYSDATETIME())",
                cancellationToken: Ct));
        }
    }

    private static async Task<int> LancIgazitasFeladatAsync(string db, string parameterek, string indoklas)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, AdatkorId, Parameterek, Indoklas, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id "
                + "VALUES ('LancIgazitas', @Szallas, @Parameterek, @Indoklas, 'Kezi', 'Fut', SYSDATETIME())",
                new { Szallas, Parameterek = parameterek, Indoklas = indoklas },
                cancellationToken: Ct));
        }
    }

    private static VegrehajtandoFeladat LancIgazitasFeladat(int id, string indoklas, int? elonezetId) => new(
        id,
        new FeladatKeres(
            FeladatTipus.LancIgazitas,
            FeladatForras.Kezi,
            Szallas,
            indoklas,
            null,
            new DateOnly(2026, 12, 10),
            new DateOnly(2026, 12, 11),
            IntervallumForrasa.SupportKozles,
            elonezetId),
        new KuldesiIdoszak(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11)));

    private static async Task<Dictionary<int, KuldesSor>> KuldesekAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<KuldesSor>(new CommandDefinition(
                "SELECT Id, IdoszakEleje, IdoszakVege, FolyamatStatuszId, Checksum, UzenetAzonosito FROM KuldesLog",
                cancellationToken: Ct));
            return sorok.ToDictionary(s => s.Id);
        }
    }

    private static async Task<IReadOnlyList<EsemenySor>> EsemenyekAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<EsemenySor>(new CommandDefinition(
                "SELECT KuldesLogId, RegiStatusz, UjStatusz, Uzenet, KuldesFeladatId FROM KuldesLogEsemeny ORDER BY Id",
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private static async Task<IReadOnlyList<string>> HibaMsgDataAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<string>(new CommandDefinition(
                "SELECT CAST(MSGDATA AS nvarchar(max)) FROM ERRORS ORDER BY ID",
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private SqlKuldesLogRepository Repo(string db) => new(new SqlDbKapcsolatGyar(db), new AllapotGep(_ido), _ido, _zona);

    private KuldesFolyamat Folyamat(string db)
    {
        var kapcsolat = new SqlDbKapcsolatGyar(db);
        var repo = Repo(db);
        var hibaNaplo = new SqlHibaNaplo(kapcsolat, _ido, _zona);
        var egyeztetes = new AutomatikusEgyeztetes(repo, new EgyeztetesSzabaly(new AllapotGep(_ido)), hibaNaplo, _ido, _zona);
        var statusz = new StatuszLekerdezes(
            repo,
            _dwh,
            new SqlDwhHibanaploRepository(kapcsolat, _ido, _zona),
            hibaNaplo,
            new FeltoltesUjraprobalas(1, TimeSpan.FromSeconds(30)),
            egyeztetes,
            _ido);

        // Üres csomag: a Deperson nem hívódik (BR-21).
        return new KuldesFolyamat(
            repo,
            new SqlLevalogato(kapcsolat),
            new HttpDeperson(_httpClient, new DepersonBeallitasok(new Uri("http://deperson.invalid/"), TimeSpan.FromSeconds(1))),
            new TarGzIro(),
            new SqlCsomagtar(kapcsolat, _ido, _zona),
            _feltolto,
            hibaNaplo,
            statusz,
            new KuldesBeallitasok("735638", "735638", "1.0", "1.0.622.0"),
            _ido,
            _zona);
    }

    private sealed record KuldesSor(int Id, DateTime IdoszakEleje, DateTime? IdoszakVege, int FolyamatStatuszId, string? Checksum, string? UzenetAzonosito);

    private sealed record EsemenySor(int KuldesLogId, int? RegiStatusz, int UjStatusz, string Uzenet, int? KuldesFeladatId);

    private sealed class KamuDwh : IDwhStatusz
    {
        public Queue<StatuszValasz> Statuszok { get; } = new();

        public HibanaploValasz Hibanaplo { get; set; } =
            new HibanaploValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.Egyeb, null, "nem várt hívás"));

        public Task<StatuszValasz> StatuszAsync(string documentId, CancellationToken cancellationToken) =>
            Task.FromResult(Statuszok.Dequeue());

        public Task<HibanaploValasz> HibanaploAsync(string documentId, CancellationToken cancellationToken) =>
            Task.FromResult(Hibanaplo);
    }

    private sealed class KamuFeltolto : IDwhFeltolto
    {
        public List<FeltoltesMetaadat> Hivasok { get; } = [];

        public Task<FeltoltesEredmeny> FeltoltAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken)
        {
            Hivasok.Add(metaadat);
            return Task.FromResult<FeltoltesEredmeny>(new FeltoltesEredmeny.Atvett("DOC-UJ", 60));
        }
    }
}

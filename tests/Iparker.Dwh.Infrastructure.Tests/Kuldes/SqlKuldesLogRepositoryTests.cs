using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Formazas;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;
using static Iparker.Dwh.Infrastructure.Tests.Adatbazis.KuldesTesztSema;

namespace Iparker.Dwh.Infrastructure.Tests.Kuldes;

/// <summary>
/// A <c>KuldesLog</c> és a <c>KuldesLogEsemeny</c> repója valós MSSQL-en (SPEC 8.1, 8.2, 15.4): csomagverzió (BR-14), utolsó
/// sikeres küldés (BR-10, BR-13, BR-54), nullable modell (R-08), állapotváltás eseménnyel egy tranzakcióban (BR-52, BR-53).
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class SqlKuldesLogRepositoryTests
{
    // 2026-07-15 23:30 UTC = 2026-07-16 01:30 Budapest (nyári idő): a helyi és az UTC nap is eltér.
    private static readonly DateTimeOffset _most = new(2026, 7, 15, 23, 30, 0, TimeSpan.Zero);
    private static readonly DateTime _mostHelyi = new(2026, 7, 16, 1, 30, 0, DateTimeKind.Unspecified);

    private static readonly KuldesiIdoszak _idoszak = new(new DateOnly(2026, 12, 12), new DateOnly(2026, 12, 14));
    private static readonly Guid _feladas = new("0f8fad5b-d9cb-469f-a165-70867728950e");

    private readonly MsSqlFixture _fixture;
    private readonly RogzitettIdo _ido = new(_most);
    private readonly AllapotGep _gep;

    public SqlKuldesLogRepositoryTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
        _gep = new AllapotGep(_ido);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public async Task BR14_a_korabbi_sorszamok_allapottol_fuggetlenul_az_azonos_adatkoru_es_idoszaku_kuldesekbol()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        // Azonos adatkör és időszak: elutasított, megszakadt, sikeres és bizonytalan küldés is számít.
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, _idoszak.Ig, 0, SikertelenFeltoltes);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, _idoszak.Ig, 1, Megszakadt);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, _idoszak.Ig, 3, Sikeres);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, _idoszak.Ig, 2, Bizonytalan);

        // Nem számít: más időszak vége, más kezdete, más adatkör, hiányzó időszak-vég.
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, _idoszak.Ig.AddDays(1), 7, Sikeres);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol.AddDays(-1), _idoszak.Ig, 8, Sikeres);
        await RegiKuldesAsync(db, Uzlet, _idoszak.Tol, _idoszak.Ig, 9, Sikeres);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, null, 10, SikertelenFeltoltes);

        var sorszamok = await Repo(db).KorabbiSorszamokAsync(Szallas, _idoszak, Ct);

        Assert.Equal([0, 1, 2, 3], sorszamok.Order());
        Assert.Equal(4, CsomagVerzio.Kovetkezo(sorszamok));
    }

    [Fact]
    public async Task BR14_korabbi_kuldes_nelkul_nincs_sorszam_es_a_verzio_0()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol.AddDays(-3), _idoszak.Tol.AddDays(-1), 0, Sikeres);

        var sorszamok = await Repo(db).KorabbiSorszamokAsync(Szallas, _idoszak, Ct);

        Assert.Empty(sorszamok);
        Assert.Equal(0, CsomagVerzio.Kovetkezo(sorszamok));
    }

    [Fact]
    public async Task BR10_BR54_az_utolso_sikeres_az_50_vagy_6_allapotu_legnagyobb_azonositoju_kuldes()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await RegiKuldesAsync(db, Szallas, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 1), 0, Sikeres);
        var vart = await RegiKuldesAsync(db, Szallas, new DateOnly(2026, 12, 2), new DateOnly(2026, 12, 2), 0, Figyelmeztetes);
        await RegiKuldesAsync(db, Szallas, new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 3), 0, SikertelenFeltoltes);
        await RegiKuldesAsync(db, Szallas, new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 3), 1, Bizonytalan);
        await RegiKuldesAsync(db, Szallas, new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 3), 2, CsomagHibas);
        await RegiKuldesAsync(db, Uzlet, new DateOnly(2026, 12, 9), new DateOnly(2026, 12, 9), 0, Sikeres);

        var utolso = await Repo(db).UtolsoSikeresAsync(Szallas, Ct);

        Assert.NotNull(utolso);
        Assert.Equal(vart, utolso.Id);
        Assert.Equal(new DateOnly(2026, 12, 2), utolso.IdoszakVege);
        Assert.Equal(Figyelmeztetes, utolso.FolyamatStatuszId);
    }

    [Fact]
    public async Task BR13_sikeres_kuldes_nelkul_nincs_utolso_sikeres()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await RegiKuldesAsync(db, Szallas, _idoszak.Tol, _idoszak.Ig, 0, SikertelenFeltoltes);
        await RegiKuldesAsync(db, Uzlet, _idoszak.Tol, _idoszak.Ig, 0, Sikeres);

        Assert.Null(await Repo(db).UtolsoSikeresAsync(Szallas, Ct));
    }

    [Fact]
    public async Task R08_a_hianyzo_mezoju_regi_rekord_is_beolvashato_a_null_szoveg_checksum_hianyzo_ertek()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        // Csak a kötelező oszlopok: a Checksum az alapértéket ('null' szöveg) kapja, a többi NULL vagy alapérték.
        await TesztSorok.BeszurAsync(
            db,
            "KuldesLog",
            new Dictionary<string, object?>
            {
                ["IdoszakEleje"] = new DateTime(2026, 12, 12),
                ["FeladasAzonosito"] = _feladas.ToString("D"),
                ["AdatkorId"] = Szallas,
            },
            Ct);
        var alapertekes = await UtolsoIdAsync(db);
        var explicitNull = await RegiKuldesAsync(db, Szallas, _idoszak.Tol, null, 0, SikertelenFeltoltes);

        var repo = Repo(db);
        var kuldes = await repo.LekerAsync(alapertekes, Ct);
        var masik = await repo.LekerAsync(explicitNull, Ct);

        Assert.Equal(
            new KuldesLog(alapertekes, new DateOnly(2026, 12, 12), null, 0, null, null, false, Csomagelokeszites, null, _feladas.ToString("D"), null, null, Szallas, null),
            kuldes);
        Assert.NotNull(masik);
        Assert.Null(masik.Checksum);
        Assert.Null(masik.IdoszakVege);
    }

    [Fact]
    public async Task Nem_letezo_kuldes_lekerese_null()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        Assert.Null(await Repo(db).LekerAsync(12345, Ct));
    }

    [Fact]
    public async Task BR52_az_uj_kuldes_1_es_allapottal_es_null_1_esemennyel_jon_letre_helyi_idovel()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);
        var feladatId = await FeladatotLetrehozAsync(db);

        var id = await repo.LetrehozAsync(
            new UjKuldesLog(Szallas, _idoszak, 2, _feladas, "iparker_szallas_735638_735638_20261212_20261214_2.tar.gz", new string('a', 32), Ures: false),
            kuldesFeladatId: feladatId,
            Ct);

        Assert.True(id > 0);
        var kuldes = await repo.LekerAsync(id, Ct);
        Assert.Equal(
            new KuldesLog(
                id,
                _idoszak.Tol,
                _idoszak.Ig,
                2,
                new string('a', 32),
                "iparker_szallas_735638_735638_20261212_20261214_2.tar.gz",
                false,
                Csomagelokeszites,
                null,
                _feladas.ToString("D"),
                null,
                null,
                Szallas,
                _mostHelyi),
            kuldes);

        var esemeny = Assert.Single(await EsemenyekAsync(db));
        Assert.Equal(new EsemenySor(esemeny.Id, id, _mostHelyi, null, Csomagelokeszites, "[Kuldes]", feladatId), esemeny);
    }

    [Fact]
    public async Task BR52_az_allapotvaltas_a_mezokkel_es_az_esemennyel_egyutt_irodik_a_null_mezo_nem_valtozik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);
        var id = await repo.LetrehozAsync(new UjKuldesLog(Szallas, _idoszak, 0, _feladas, Fajlnev: "csomag.tar.gz"), null, Ct);
        var feladatId = await FeladatotLetrehozAsync(db);

        var feladas = new DateTimeOffset(2026, 7, 15, 23, 45, 10, TimeSpan.Zero);
        await repo.AllapototValtAsync(
            Valt(id, Csomagelokeszites, KuldesInditasa, "feltöltés indul", feladatId),
            new KuldesLogAdatok(FeladasIdopontja: feladas, Checksum: new string('b', 32), Ures: true),
            Ct);
        await repo.AllapototValtAsync(
            Valt(id, KuldesInditasa, Feltoltve),
            new KuldesLogAdatok(UzenetAzonosito: "DOC-123", VarakozasiIdo: 600),
            Ct);

        var kuldes = await repo.LekerAsync(id, Ct);
        Assert.NotNull(kuldes);
        Assert.Equal(Feltoltve, kuldes.FolyamatStatuszId);
        Assert.Equal("DOC-123", kuldes.UzenetAzonosito);
        Assert.Equal(600, kuldes.VarakozasiIdo);
        Assert.Equal(new DateTime(2026, 7, 16, 1, 45, 10, DateTimeKind.Unspecified), kuldes.FeladasIdopontja);
        Assert.Equal(new string('b', 32), kuldes.Checksum);
        Assert.True(kuldes.Ures);
        Assert.Equal("csomag.tar.gz", kuldes.Fajlnev);

        var esemenyek = await EsemenyekAsync(db);
        Assert.Equal(
            [(null, Csomagelokeszites, "[Kuldes]", null), (Csomagelokeszites, KuldesInditasa, "[Kuldes] feltöltés indul", feladatId), (KuldesInditasa, Feltoltve, "[Kuldes]", (int?)null)],
            esemenyek.Select(e => (e.RegiStatusz, e.UjStatusz, e.Uzenet, e.KuldesFeladatId)));
    }

    [Fact]
    public async Task BR52_ha_az_allapot_kozben_megvaltozott_sem_a_kuldes_sem_az_esemeny_nem_irodik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);
        var id = await repo.LetrehozAsync(new UjKuldesLog(Szallas, _idoszak, 0, _feladas), null, Ct);

        // A hívó 2-esnek hiszi, de még 1-es.
        var kivetel = await Assert.ThrowsAsync<AllapotUtkozesException>(() =>
            repo.AllapototValtAsync(Valt(id, KuldesInditasa, Feltoltve), new KuldesLogAdatok(UzenetAzonosito: "DOC-1"), Ct));

        Assert.Equal(id, kivetel.KuldesLogId);
        var kuldes = await repo.LekerAsync(id, Ct);
        Assert.NotNull(kuldes);
        Assert.Equal(Csomagelokeszites, kuldes.FolyamatStatuszId);
        Assert.Null(kuldes.UzenetAzonosito);
        Assert.Single(await EsemenyekAsync(db));
    }

    [Fact]
    public async Task BR52_nem_letezo_kuldes_allapotvaltasa_utkozes()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        await Assert.ThrowsAsync<AllapotUtkozesException>(() =>
            Repo(db).AllapototValtAsync(Valt(999, Csomagelokeszites, KuldesInditasa), null, Ct));

        Assert.Empty(await EsemenyekAsync(db));
    }

    [Fact]
    public async Task BR53_a_kezzel_osszerakott_tiltott_valtast_a_repo_is_elutasitja()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);
        var id = await repo.LetrehozAsync(new UjKuldesLog(Szallas, _idoszak, 0, _feladas), null, Ct);

        var tiltott = new AllapotValtas(id, Csomagelokeszites, Sikeres, _most, ValtasForrasa.Kuldes, null, null);
        await Assert.ThrowsAsync<TiltottAllapotValtasException>(() => repo.AllapototValtAsync(tiltott, null, Ct));

        var kuldes = await repo.LekerAsync(id, Ct);
        Assert.Equal(Csomagelokeszites, kuldes!.FolyamatStatuszId);
        Assert.Single(await EsemenyekAsync(db));
    }

    [Fact]
    public async Task Regi_allapot_nelkuli_valtas_nem_allapotvaltas_hanem_letrehozas()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var valtas = new AllapotValtas(1, null, Csomagelokeszites, _most, ValtasForrasa.Kuldes, null, null);

        await Assert.ThrowsAsync<ArgumentException>(() => Repo(db).AllapototValtAsync(valtas, null, Ct));
    }

    [Fact]
    public async Task SPEC81_a_null_szoveg_nem_irhato_checksumkent()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            repo.LetrehozAsync(new UjKuldesLog(Szallas, _idoszak, 0, _feladas, Checksum: "null"), null, Ct));
        Assert.Empty(await EsemenyekAsync(db));

        var id = await repo.LetrehozAsync(new UjKuldesLog(Szallas, _idoszak, 0, _feladas), null, Ct);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            repo.AllapototValtAsync(Valt(id, Csomagelokeszites, KuldesInditasa), new KuldesLogAdatok(Checksum: "NULL"), Ct));
    }

    [Fact]
    public async Task BR52_az_esemeny_uzenete_a_forrassal_es_2000_karakterre_vagva_kerul_be()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var repo = Repo(db);
        var id = await repo.LetrehozAsync(new UjKuldesLog(Szallas, _idoszak, 0, _feladas), null, Ct);

        await repo.AllapototValtAsync(Valt(id, Csomagelokeszites, KuldesInditasa, "Ő" + new string('x', 2500)), null, Ct);

        var uzenet = (await EsemenyekAsync(db))[^1].Uzenet;
        Assert.NotNull(uzenet);
        Assert.Equal(AllapotValtas.UzenetMaxHossz, uzenet.Length);
        Assert.StartsWith("[Kuldes] Őxxx", uzenet, StringComparison.Ordinal);
    }

    private static async Task<int> RegiKuldesAsync(string db, int adatkor, DateOnly tol, DateOnly? ig, int sorszam, int statusz)
    {
        await TesztSorok.BeszurAsync(
            db,
            "KuldesLog",
            new Dictionary<string, object?>
            {
                ["IdoszakEleje"] = tol.ToDateTime(TimeOnly.MinValue),
                ["IdoszakVege"] = ig?.ToDateTime(TimeOnly.MinValue),
                ["KuldesSorszama"] = sorszam,
                ["Checksum"] = null,
                ["FolyamatStatuszId"] = statusz,
                ["FeladasAzonosito"] = _feladas.ToString("D"),
                ["AdatkorId"] = adatkor,
            },
            Ct);

        return await UtolsoIdAsync(db);
    }

    // A KuldesLogEsemeny.KuldesFeladatId valódi feladatra mutat (FK, 8.2).
    private static async Task<int> FeladatotLetrehozAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id VALUES ('NapiKuldes', 'Utemezett', 'Fut', SYSDATETIME())",
                cancellationToken: Ct));
        }
    }

    private static async Task<int> UtolsoIdAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT MAX(Id) FROM KuldesLog", cancellationToken: Ct));
        }
    }

    private static async Task<IReadOnlyList<EsemenySor>> EsemenyekAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<EsemenySor>(new CommandDefinition(
                "SELECT Id, KuldesLogId, Idopont, RegiStatusz, UjStatusz, Uzenet, KuldesFeladatId FROM KuldesLogEsemeny ORDER BY Id",
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private SqlKuldesLogRepository Repo(string db) => new(new SqlDbKapcsolatGyar(db), _gep, _ido, Budapest);

    private AllapotValtas Valt(int id, int regi, int uj, string? uzenet = null, int? feladat = null) =>
        _gep.Valt(id, regi, uj, ValtasForrasa.Kuldes, uzenet, feladat)!;

    private sealed record EsemenySor(
        long Id,
        int KuldesLogId,
        DateTime Idopont,
        int? RegiStatusz,
        int UjStatusz,
        string? Uzenet,
        int? KuldesFeladatId);
}

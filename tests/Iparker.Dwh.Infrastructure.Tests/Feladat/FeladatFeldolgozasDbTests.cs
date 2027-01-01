using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Feladat;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Iparker.Dwh.Infrastructure.Zarolas;
using Microsoft.Data.SqlClient;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;
using static Iparker.Dwh.Infrastructure.Tests.Adatbazis.KuldesTesztSema;

namespace Iparker.Dwh.Infrastructure.Tests.Feladat;

/// <summary>
/// A feladatfeldolgozó adatbázis-oldala valós MSSQL-en (SPEC 9.4/2, 0.21; FR-19, FR-20, BR-70): atomikus kivétel, lezárás,
/// a validáció küldéslistája, és a <see cref="FeladatFeldolgozas"/> egy köre a valós zárral és repókkal.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class FeladatFeldolgozasDbTests
{
    private const string Peldany = "TESZTGEP 1.0.0";

    // 2027-01-01 10:00 UTC = 11:00 Budapest; a tegnap 2026-12-31.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 10, 0, 0, TimeSpan.Zero);
    private static readonly DateTime _mostHelyi = new(2027, 1, 1, 11, 0, 0, DateTimeKind.Unspecified);

    private readonly MsSqlFixture _fixture;

    public FeladatFeldolgozasDbTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public async Task SPEC942_a_legregebbi_varakozo_feladatot_veszi_ki_es_Fut_allapotba_teszi()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var kesobbi = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(10));
        var legregebbi = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9), parameterek: """{"Tol":"2026-12-01","Ig":"2026-12-02"}""", indoklas: "próba");
        await FeladatAsync(db, FeladatAllapot.Kesz, Ido(8));
        await FeladatAsync(db, FeladatAllapot.Fut, Ido(7));
        await FeladatAsync(db, FeladatAllapot.Visszavonva, Ido(6));
        var repo = FeladatRepo(db);

        var kivett = await repo.KovetkezotKiveszAsync(Peldany, Ct);

        Assert.Equal(
            new KivettFeladat(legregebbi, "DryRun", "Kezi", Szallas, """{"Tol":"2026-12-01","Ig":"2026-12-02"}""", "próba", Ido(9)),
            kivett);
        var sor = await SorAsync(db, legregebbi);
        Assert.Equal((FeladatAllapot.Fut, (DateTime?)_mostHelyi, (string?)Peldany), (sor.Allapot, sor.KezdesIdopontja, sor.WorkerPeldany));

        Assert.Equal(kesobbi, (await repo.KovetkezotKiveszAsync(Peldany, Ct))?.Id);
        Assert.Null(await repo.KovetkezotKiveszAsync(Peldany, Ct));
    }

    [Fact]
    public async Task FR17_a_kivett_feladat_a_webes_visszavonassal_mar_nem_vonhato_vissza()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var kivenni = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9));
        var visszavonni = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(10));
        await FeladatRepo(db).KovetkezotKiveszAsync(Peldany, Ct);

        // A webes modul visszavonása (SPEC 8.3): csak Varakozik → Visszavonva.
        Assert.Equal(0, await WebesVisszavonasAsync(db, kivenni));
        Assert.Equal(1, await WebesVisszavonasAsync(db, visszavonni));

        Assert.Equal(FeladatAllapot.Fut, (await SorAsync(db, kivenni)).Allapot);
        Assert.Null(await FeladatRepo(db).KovetkezotKiveszAsync(Peldany, Ct));
    }

    [Fact]
    public async Task SPEC942_azonos_keresidopontnal_az_azonosito_dont()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var elso = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9));
        await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9));

        Assert.Equal(elso, (await FeladatRepo(db).KovetkezotKiveszAsync(Peldany, Ct))?.Id);
    }

    [Fact]
    public async Task SPEC942_parhuzamos_kivetelnel_minden_feladatot_egyszer_kapnak_meg()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var idk = new List<int>();
        for (var i = 0; i < 10; i++)
        {
            idk.Add(await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9).AddSeconds(i)));
        }

        var kivettek = await Task.WhenAll(Enumerable.Range(0, 14).Select(_ => FeladatRepo(db).KovetkezotKiveszAsync(Peldany, Ct)));

        Assert.Equal(idk, kivettek.OfType<KivettFeladat>().Select(f => f.Id).Order());
        Assert.Equal(4, kivettek.Count(f => f is null));
    }

    [Fact]
    public async Task SPEC942_a_worker_peldany_a_oszlop_hosszara_vagodik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var id = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9));

        await FeladatRepo(db).KovetkezotKiveszAsync(new string('x', 150), Ct);

        Assert.Equal(new string('x', SqlKuldesFeladatRepository.WorkerPeldanyHossz), (await SorAsync(db, id)).WorkerPeldany);
    }

    [Fact]
    public async Task SPEC942_a_lezaras_csak_futo_feladatot_zar_le_a_kuldessel()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var kuldes = await KuldesAsync(db, Szallas, 1, 30, Sikeres);
        var fut = await FeladatAsync(db, FeladatAllapot.Fut, Ido(9));
        var varakozo = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9));
        var repo = FeladatRepo(db);

        Assert.True(await repo.LezarAsync(fut, FeladatLezaras.Kesz("kész", kuldes), Ct));
        Assert.False(await repo.LezarAsync(varakozo, FeladatLezaras.Hibas("nem fut"), Ct));

        var sor = await SorAsync(db, fut);
        Assert.Equal(
            (FeladatAllapot.Kesz, (DateTime?)_mostHelyi, (string?)"kész", (int?)kuldes),
            (sor.Allapot, sor.BefejezesIdopontja, sor.EredmenyUzenet, sor.KuldesLogId));
        var valtozatlan = await SorAsync(db, varakozo);
        Assert.Equal((FeladatAllapot.Varakozik, (DateTime?)null, (string?)null), (valtozatlan.Allapot, valtozatlan.BefejezesIdopontja, valtozatlan.EredmenyUzenet));
    }

    [Theory]
    [InlineData(FeladatAllapot.Fut)]
    [InlineData(FeladatAllapot.Varakozik)]
    [InlineData(FeladatAllapot.Visszavonva)]
    public async Task SPEC942_futo_feladat_csak_Kesz_vagy_Hibas_allapotba_zarhato(string allapot)
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var id = await FeladatAsync(db, FeladatAllapot.Fut, Ido(9));

        await Assert.ThrowsAsync<ArgumentException>(() => FeladatRepo(db).LezarAsync(id, new FeladatLezaras(allapot, "x"), Ct));
        Assert.Equal(FeladatAllapot.Fut, (await SorAsync(db, id)).Allapot);
    }

    [Fact]
    public async Task FR19_a_validacio_kuldeslistaja_adatkorre_szurve_a_megszakadt_feltoltes_jelzesevel()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var sikeres = await KuldesAsync(db, Szallas, 1, 20, Sikeres);
        var feltoltesKozben = await KuldesAsync(db, Szallas, 21, 21, Megszakadt);
        await EsemenyAsync(db, feltoltesKozben, KuldesInditasa, Megszakadt);
        var elokeszitesKozben = await KuldesAsync(db, Szallas, 22, 22, Megszakadt);
        await EsemenyAsync(db, elokeszitesKozben, Csomagelokeszites, Megszakadt);
        var esemenyNelkul = await KuldesAsync(db, Szallas, 23, 23, Megszakadt);
        var regiVegNelkul = await KuldesAsync(db, Szallas, 24, null, SikertelenFeltoltes);
        var uzlet = await KuldesAsync(db, Uzlet, 1, 20, Feltoltve, "DOC-1");

        var szallas = await KuldesRepo(db).FeladatKuldesekAsync(Szallas, Ct);

        Assert.Equal(
            [
                new FeladatKuldes(sikeres, Szallas, Idoszak(1, 20), Sikeres),
                new FeladatKuldes(feltoltesKozben, Szallas, Idoszak(21, 21), Megszakadt, FeltoltesKozbenMegszakadt: true),
                new FeladatKuldes(elokeszitesKozben, Szallas, Idoszak(22, 22), Megszakadt),
                new FeladatKuldes(esemenyNelkul, Szallas, Idoszak(23, 23), Megszakadt, FeltoltesKozbenMegszakadt: true),
                new FeladatKuldes(regiVegNelkul, Szallas, Idoszak(24, 24), SikertelenFeltoltes),
            ],
            szallas);

        var mind = await KuldesRepo(db).FeladatKuldesekAsync(null, Ct);
        Assert.Equal(6, mind.Count);
        Assert.Equal(new FeladatKuldes(uzlet, Uzlet, Idoszak(1, 20), Feltoltve, "DOC-1"), mind[^1]);
    }

    [Fact]
    public async Task FR19_a_901_re_valtas_utolso_esemenye_szamit()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var id = await KuldesAsync(db, Szallas, 1, 1, Megszakadt);
        await EsemenyAsync(db, id, KuldesInditasa, Megszakadt);
        await EsemenyAsync(db, id, Csomagelokeszites, Megszakadt);

        Assert.False(Assert.Single(await KuldesRepo(db).FeladatKuldesekAsync(Szallas, Ct)).FeltoltesKozbenMegszakadt);
    }

    [Fact]
    public async Task SPEC942_egy_kor_valos_zarral_es_repokkal_Kesz()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await KuldesAsync(db, Szallas, 1, 30, Sikeres);

        // A végrehajtó „által létrehozott” küldés: nem sikeres, a láncot nem léptette (a validáció előtte fut).
        var letrehozott = await KuldesAsync(db, Szallas, 31, 31, SikertelenFeltoltes);
        var id = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9), tipus: "PotloKuldes");
        var vegrehajto = new KamuVegrehajto(FeladatTipus.PotloKuldes, FeladatLezaras.Kesz("pótolva", letrehozott));

        var eredmeny = await Feldolgozo(db, vegrehajto).EgyetFeldolgozAsync(Peldany, Ct);

        var f = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(eredmeny);
        Assert.Equal(FeladatKimenet.Vegrehajtva, f.Kimenet);
        Assert.True(f.Lezarva);
        Assert.Equal(Idoszak(31, 31), Assert.Single(vegrehajto.Hivasok).Idoszak);
        var sor = await SorAsync(db, id);
        Assert.Equal((FeladatAllapot.Kesz, (string?)"pótolva", (int?)letrehozott), (sor.Allapot, sor.EredmenyUzenet, sor.KuldesLogId));
    }

    [Fact]
    public async Task FR20_mas_altal_tartott_zarnal_a_feladat_Varakozik_marad()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var id = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9), tipus: "PotloKuldes");
        var masik = await new SqlKuldesiZar(new SqlDbKapcsolatGyar(db)).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(masik);

        await using (masik)
        {
            var eredmeny = await Feldolgozo(db, new KamuVegrehajto(FeladatTipus.PotloKuldes, FeladatLezaras.Kesz("x"))).EgyetFeldolgozAsync(Peldany, Ct);

            Assert.Same(FeldolgozasEredmeny.ZarFoglalt, eredmeny);
            Assert.Equal(FeladatAllapot.Varakozik, (await SorAsync(db, id)).Allapot);
        }
    }

    [Fact]
    public async Task FR19_az_ujravalidalas_a_valos_kuldeslistaval_utasit_el()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await KuldesAsync(db, Szallas, 1, 30, Sikeres);
        await KuldesAsync(db, Szallas, 31, 31, Feltoltve, "DOC-2");
        var id = await FeladatAsync(db, FeladatAllapot.Varakozik, Ido(9), tipus: "PotloKuldes");

        var eredmeny = await Feldolgozo(db, new KamuVegrehajto(FeladatTipus.PotloKuldes, FeladatLezaras.Kesz("x"))).EgyetFeldolgozAsync(Peldany, Ct);

        var f = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(eredmeny);
        Assert.Equal(FeladatKimenet.Ervenytelen, f.Kimenet);
        Assert.Contains(FeladatHibaOka.FolyamatbanLevoKuldes, f.ElutasitasOkai);
        Assert.Equal(FeladatAllapot.Hibas, (await SorAsync(db, id)).Allapot);
    }

    private static DateTime Ido(int ora) => new(2027, 1, 1, ora, 0, 0, DateTimeKind.Unspecified);

    private static KuldesiIdoszak Idoszak(int tolNap, int igNap) => new(Nap(tolNap), Nap(igNap));

    // A december napjai; a 31 utáni nap január.
    private static DateOnly Nap(int nap) => new DateOnly(2026, 12, 1).AddDays(nap - 1);

    private static SqlKuldesFeladatRepository FeladatRepo(string db) => new(new SqlDbKapcsolatGyar(db), new RogzitettIdo(_most), Budapest);

    private static SqlKuldesLogRepository KuldesRepo(string db) =>
        new(new SqlDbKapcsolatGyar(db), new AllapotGep(new RogzitettIdo(_most)), new RogzitettIdo(_most), Budapest);

    private static FeladatFeldolgozas Feldolgozo(string db, IFeladatVegrehajto vegrehajto) =>
        new(new SqlKuldesiZar(new SqlDbKapcsolatGyar(db)), FeladatRepo(db), KuldesRepo(db), [vegrehajto], new RogzitettIdo(_most), Budapest);

    private static async Task<int> FeladatAsync(
        string db,
        string allapot,
        DateTime keres,
        string tipus = "DryRun",
        string? parameterek = null,
        string? indoklas = null)
    {
        var p = new DynamicParameters(new { Tipus = tipus, Allapot = allapot, AdatkorId = Szallas, Parameterek = parameterek, Indoklas = indoklas });
        p.Add("Keres", keres, System.Data.DbType.DateTime2);
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, AdatkorId, Parameterek, Indoklas, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id "
                + "VALUES (@Tipus, @AdatkorId, @Parameterek, @Indoklas, 'Kezi', @Allapot, @Keres)",
                p,
                cancellationToken: Ct));
        }
    }

    private static async Task<int> KuldesAsync(string db, int adatkor, int tolNap, int? igNap, int statusz, string? uzenetAzonosito = null)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesLog (IdoszakEleje, IdoszakVege, FolyamatStatuszId, UzenetAzonosito, FeladasAzonosito, AdatkorId) "
                + "OUTPUT INSERTED.Id VALUES (@Tol, @Ig, @Statusz, @Uzenet, @Feladas, @Adatkor)",
                new
                {
                    Tol = Nap(tolNap).ToDateTime(TimeOnly.MinValue),
                    Ig = igNap is { } ig ? Nap(ig).ToDateTime(TimeOnly.MinValue) : (DateTime?)null,
                    Statusz = statusz,
                    Uzenet = uzenetAzonosito,
                    Feladas = Guid.Empty.ToString("D"),
                    Adatkor = adatkor,
                },
                cancellationToken: Ct));
        }
    }

    private static async Task EsemenyAsync(string db, int kuldesLogId, int regi, int uj)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            await kapcsolat.ExecuteAsync(new CommandDefinition(
                "INSERT INTO KuldesLogEsemeny (KuldesLogId, Idopont, RegiStatusz, UjStatusz) VALUES (@Id, SYSDATETIME(), @Regi, @Uj)",
                new { Id = kuldesLogId, Regi = regi, Uj = uj },
                cancellationToken: Ct));
        }
    }

    private static async Task<int> WebesVisszavonasAsync(string db, int id)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteAsync(new CommandDefinition(
                "UPDATE KuldesFeladat SET Allapot = 'Visszavonva' WHERE Id = @Id AND Allapot = 'Varakozik'",
                new { Id = id },
                cancellationToken: Ct));
        }
    }

    private static async Task<FeladatSor> SorAsync(string db, int id)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.QuerySingleAsync<FeladatSor>(new CommandDefinition(
                "SELECT Allapot, KezdesIdopontja, BefejezesIdopontja, EredmenyUzenet, KuldesLogId, WorkerPeldany FROM KuldesFeladat WHERE Id = @Id",
                new { Id = id },
                cancellationToken: Ct));
        }
    }

    private sealed record FeladatSor(
        string Allapot,
        DateTime? KezdesIdopontja,
        DateTime? BefejezesIdopontja,
        string? EredmenyUzenet,
        int? KuldesLogId,
        string? WorkerPeldany);

    private sealed class KamuVegrehajto(FeladatTipus tipus, FeladatLezaras lezaras) : IFeladatVegrehajto
    {
        public List<VegrehajtandoFeladat> Hivasok { get; } = [];

        public FeladatTipus Tipus => tipus;

        public Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
        {
            Hivasok.Add(feladat);
            return Task.FromResult(lezaras);
        }
    }
}

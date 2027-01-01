using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Feladat;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Iparker.Dwh.Infrastructure.Zarolas;
using Microsoft.Data.SqlClient;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;
using static Iparker.Dwh.Infrastructure.Tests.Adatbazis.KuldesTesztSema;

namespace Iparker.Dwh.Infrastructure.Tests.Indulas;

/// <summary>
/// A megszakadt küldések felismerése valós MSSQL-en (BR-55, FR-06, BR-52, BR-70): a helyi folyamatban lévő küldések
/// lekérdezése, a futó feladatok lezárása és a 901-es váltás eseménnyel, a küldési zár alatt.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class MegszakadtFelismeresIntegracioTests
{
    // 2026-12-31 16:00 UTC = 17:00 Budapest (téli idő).
    private static readonly DateTimeOffset _most = new(2026, 12, 31, 16, 0, 0, TimeSpan.Zero);
    private static readonly DateTime _mostHelyi = new(2026, 12, 31, 17, 0, 0, DateTimeKind.Unspecified);

    private readonly MsSqlFixture _fixture;
    private readonly RogzitettIdo _ido = new(_most);

    public MegszakadtFelismeresIntegracioTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public async Task BR55_a_helyi_folyamatban_levo_kuldesek_az_1es_es_2es_allapotuak_mindket_adatkorbol()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var elso = await KuldesAsync(db, Szallas, Csomagelokeszites);
        await KuldesAsync(db, Szallas, Sikeres);
        var masodik = await KuldesAsync(db, Uzlet, KuldesInditasa);
        foreach (var statusz in new[] { Feldolgozas, Feltoltve, Figyelmeztetes, SikertelenFeltoltes, Megszakadt, Bizonytalan })
        {
            await KuldesAsync(db, Uzlet, statusz);
        }

        var kuldesek = await KuldesRepo(db).HelyiFolyamatbanAsync(Ct);

        Assert.Equal([(elso, Szallas, Csomagelokeszites), (masodik, Uzlet, KuldesInditasa)], kuldesek.Select(k => (k.Id, k.AdatkorId, k.FolyamatStatuszId)));
    }

    [Fact]
    public async Task BR55_csak_a_Fut_feladatok_zarulnak_le_Hibas_allapotba_idoponttal_es_uzenettel()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var fut1 = await FeladatAsync(db, FeladatAllapot.Fut);
        var varakozik = await FeladatAsync(db, FeladatAllapot.Varakozik);
        var kesz = await FeladatAsync(db, FeladatAllapot.Kesz);
        var fut2 = await FeladatAsync(db, FeladatAllapot.Fut);

        var lezart = await FeladatRepo(db).FutokatLezarAsync("leállt", Ct);

        Assert.Equal([fut1, fut2], lezart);
        var sorok = (await FeladatokAsync(db)).ToDictionary(f => f.Id);
        Assert.Equal((FeladatAllapot.Hibas, _mostHelyi, "leállt"), (sorok[fut1].Allapot, sorok[fut1].BefejezesIdopontja, sorok[fut1].EredmenyUzenet));
        Assert.Equal(FeladatAllapot.Hibas, sorok[fut2].Allapot);
        Assert.Equal((FeladatAllapot.Varakozik, (DateTime?)null, (string?)null), (sorok[varakozik].Allapot, sorok[varakozik].BefejezesIdopontja, sorok[varakozik].EredmenyUzenet));
        Assert.Equal(FeladatAllapot.Kesz, sorok[kesz].Allapot);
    }

    [Fact]
    public async Task BR55_BR52_induleskor_az_1es_es_2es_kuldes_901_re_valt_esemennyel_a_feladat_hibasra_zarul()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var sikeres = await KuldesAsync(db, Szallas, Sikeres);
        var elokeszites = await KuldesAsync(db, Szallas, Csomagelokeszites);
        var feltoltes = await KuldesAsync(db, Uzlet, KuldesInditasa);
        var feladat = await FeladatAsync(db, FeladatAllapot.Fut);

        var eredmeny = await Felismero(db).FelismerAsync(TimeSpan.FromSeconds(5), Ct);

        Assert.False(eredmeny.ZarFoglaltVolt);
        Assert.Equal([feladat], eredmeny.LezartFeladatok);
        Assert.Equal([new MegszakadtKuldes(elokeszites, Szallas, Csomagelokeszites), new MegszakadtKuldes(feltoltes, Uzlet, KuldesInditasa)], eredmeny.Kuldesek);
        Assert.Empty(eredmeny.Utkozottek);

        Assert.Equal(Sikeres, await StatuszAsync(db, sikeres));
        Assert.Equal(Megszakadt, await StatuszAsync(db, elokeszites));
        Assert.Equal(Megszakadt, await StatuszAsync(db, feltoltes));

        var esemenyek = await EsemenyekAsync(db);
        Assert.Equal([(elokeszites, (int?)Csomagelokeszites, Megszakadt), (feltoltes, KuldesInditasa, Megszakadt)], esemenyek.Select(e => (e.KuldesLogId, e.RegiStatusz, e.UjStatusz)));
        Assert.All(esemenyek, e =>
        {
            Assert.Equal(_mostHelyi, e.Idopont);
            Assert.Equal($"[{ValtasForrasa.MegszakadtFelismeres}] {MegszakadtFelismeres.Uzenet}", e.Uzenet);
        });

        Assert.Equal(FeladatAllapot.Hibas, Assert.Single(await FeladatokAsync(db)).Allapot);
    }

    [Fact]
    public async Task BR55_BR70_ha_mas_tartja_a_kuldesi_zarat_semmi_nem_valtozik()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var kuldes = await KuldesAsync(db, Szallas, KuldesInditasa);
        await FeladatAsync(db, FeladatAllapot.Fut);

        var masik = await new SqlKuldesiZar(new SqlDbKapcsolatGyar(db)).MegszerezAsync(TimeSpan.Zero, Ct);
        Assert.NotNull(masik);
        await using (masik)
        {
            var eredmeny = await Felismero(db).FelismerAsync(TimeSpan.Zero, Ct);

            Assert.True(eredmeny.ZarFoglaltVolt);
        }

        Assert.Equal(KuldesInditasa, await StatuszAsync(db, kuldes));
        Assert.Empty(await EsemenyekAsync(db));
        Assert.Equal(FeladatAllapot.Fut, Assert.Single(await FeladatokAsync(db)).Allapot);
    }

    private static async Task<int> KuldesAsync(string db, int adatkor, int statusz)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesLog (IdoszakEleje, IdoszakVege, FolyamatStatuszId, FeladasAzonosito, AdatkorId) "
                + "VALUES ('2026-12-30', '2026-12-30', @Statusz, '0f8fad5b-d9cb-469f-a165-70867728950e', @Adatkor); "
                + "SELECT CAST(SCOPE_IDENTITY() AS int);",
                new { Statusz = statusz, Adatkor = adatkor },
                cancellationToken: Ct));
        }
    }

    private static async Task<int> FeladatAsync(string db, string allapot)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id VALUES ('NapiKuldes', 'Utemezett', @Allapot, SYSDATETIME())",
                new { Allapot = allapot },
                cancellationToken: Ct));
        }
    }

    private static async Task<int> StatuszAsync(string db, int id)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT FolyamatStatuszId FROM KuldesLog WHERE Id = @Id", new { Id = id }, cancellationToken: Ct));
        }
    }

    private static async Task<IReadOnlyList<FeladatSor>> FeladatokAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<FeladatSor>(new CommandDefinition(
                "SELECT Id, Allapot, BefejezesIdopontja, EredmenyUzenet FROM KuldesFeladat ORDER BY Id", cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private static async Task<IReadOnlyList<EsemenySor>> EsemenyekAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<EsemenySor>(new CommandDefinition(
                "SELECT KuldesLogId, Idopont, RegiStatusz, UjStatusz, Uzenet FROM KuldesLogEsemeny ORDER BY Id", cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private SqlKuldesLogRepository KuldesRepo(string db) => new(new SqlDbKapcsolatGyar(db), new AllapotGep(_ido), _ido, Budapest);

    private SqlKuldesFeladatRepository FeladatRepo(string db) => new(new SqlDbKapcsolatGyar(db), _ido, Budapest);

    private MegszakadtFelismeres Felismero(string db) =>
        new(new SqlKuldesiZar(new SqlDbKapcsolatGyar(db)), KuldesRepo(db), FeladatRepo(db), new AllapotGep(_ido));

    private sealed record FeladatSor(int Id, string Allapot, DateTime? BefejezesIdopontja, string? EredmenyUzenet);

    private sealed record EsemenySor(int KuldesLogId, DateTime Idopont, int? RegiStatusz, int UjStatusz, string? Uzenet);
}

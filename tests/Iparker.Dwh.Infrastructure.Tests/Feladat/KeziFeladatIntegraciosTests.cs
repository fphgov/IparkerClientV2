using System.Text.Json;
using Dapper;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Core.Szivveres;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Iparker.Dwh.Infrastructure.Kapcsolatteszt;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Szivveres;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;
using static Iparker.Dwh.Infrastructure.Tests.Adatbazis.KuldesTesztSema;

namespace Iparker.Dwh.Infrastructure.Tests.Feladat;

/// <summary>
/// A nem küldő kézi feladattípusok valós MSSQL-en (T-3.11): a megszakadt küldés lezárása (FR-15) és a kapcsolatteszt
/// (FR-16, 0.27) valós adatbázis- és Deperson-próbával (WireMock), fake DWH-val. A kézi státuszlekérdezés (FR-10) a
/// <c>StatuszLekerdezesIntegraciosTests</c>-ben, a visszavonás (FR-17) a <c>FeladatFeldolgozasDbTests</c>-ben.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class KeziFeladatIntegraciosTests : IDisposable
{
    private const string Peldany = "gep1";

    // 2027-01-01 20:00 UTC = 21:00 Budapest.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 20, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    private readonly MsSqlFixture _fixture;
    private readonly WireMockServer _deperson = WireMockServer.Start();
    private readonly HttpClient _httpClient = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly KamuDwh _dwh = new();

    public KeziFeladatIntegraciosTests(MsSqlFixture fixture)
    {
        _fixture = fixture;
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _httpClient.Dispose();
        _deperson.Stop();
        _deperson.Dispose();
    }

    [Fact]
    public async Task FR15_a_megszakadt_kuldes_902_lesz_esemennyel_indoklassal_es_feladattal()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db, "KuldesLezarasa");
        var id = await KuldesAsync(db, Megszakadt, null);

        var eredmeny = await Lezaras(db).LezarAsync(id, "a DWH nem ismeri a csomagot", feladatId, Ct);

        Assert.Equal(new KuldesLezarasEredmeny(id, KuldesLezarasKimenet.Lezarva, Elvetve), eredmeny);
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            Assert.Equal(Elvetve, await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition("SELECT FolyamatStatuszId FROM KuldesLog WHERE Id = @id", new { id }, cancellationToken: Ct)));
            var esemeny = await kapcsolat.QuerySingleAsync<(int? RegiStatusz, int UjStatusz, string Uzenet, int KuldesFeladatId)>(new CommandDefinition(
                "SELECT RegiStatusz, UjStatusz, Uzenet, KuldesFeladatId FROM KuldesLogEsemeny WHERE KuldesLogId = @id",
                new { id },
                cancellationToken: Ct));
            Assert.Equal(
                (Megszakadt, Elvetve, "[AdminLezaras] Kézi lezárás (FR-15). Indoklás: a DWH nem ismeri a csomagot", feladatId),
                (esemeny.RegiStatusz, esemeny.UjStatusz, esemeny.Uzenet, esemeny.KuldesFeladatId));
        }
    }

    [Theory]
    [InlineData(Bizonytalan)]
    [InlineData(SikertelenFeltoltes)]
    [InlineData(Feltoltve)]
    public async Task FR15_BR53_nem_megszakadt_kuldes_nem_zarhato_le_es_nem_valtozik(int statusz)
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db, "KuldesLezarasa");
        var id = await KuldesAsync(db, statusz, null);

        var eredmeny = await Lezaras(db).LezarAsync(id, "indok", feladatId, Ct);

        Assert.Equal(new KuldesLezarasEredmeny(id, KuldesLezarasKimenet.NemZarhatoLe, statusz), eredmeny);
        Assert.Equal((statusz, 0), await AllapotEsEsemenyekAsync(db, id));
    }

    [Fact]
    public async Task FR15_hianyzo_kuldes()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db, "KuldesLezarasa");

        Assert.Equal(KuldesLezarasKimenet.NincsKuldes, (await Lezaras(db).LezarAsync(999, "indok", feladatId, Ct)).Kimenet);
    }

    [Fact]
    public async Task FR16_minden_lepes_rendben_az_eredmeny_a_WorkerAllapotba_kerul_a_tobbi_oszlop_valtozatlan()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        await SzivverestIrAsync(db);
        var feladatId = await FeladatAsync(db, "Kapcsolatteszt");
        await KuldesAsync(db, Sikeres, "DOC-1");
        await KuldesAsync(db, Sikeres, "DOC-2");
        await KuldesAsync(db, Megszakadt, null);
        _deperson.Given(Request.Create().UsingGet()).RespondWith(Response.Create().WithStatusCode(404));
        _dwh.Valasz = new StatuszValasz.Megjott("50");

        var eredmeny = await Futtatas(db, new Uri(_deperson.Url! + "/")).FuttatAsync(feladatId, Ct);
        var repo = new SqlKapcsolattesztRepository(new SqlDbKapcsolatGyar(db));
        Assert.True(await repo.EredmenytMentAsync(Peldany, eredmeny.Json(), Ct));

        Assert.True(eredmeny.Rendben, eredmeny.Lezaras().Uzenet);
        Assert.Equal(["DOC-2"], _dwh.DocumentIdk);
        Assert.Equal(new DateTimeOffset(2027, 1, 1, 21, 0, 0, TimeSpan.FromHours(1)), eredmeny.Idopont);
        Assert.Contains("HTTP 404", eredmeny.Lepesek[1].Uzenet, StringComparison.Ordinal);

        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sor = await kapcsolat.QuerySingleAsync<(string Verzio, string Json)>(new CommandDefinition(
                "SELECT Verzio, UtolsoKapcsolatteszt AS Json FROM WorkerAllapot WHERE Peldany = @Peldany",
                new { Peldany },
                cancellationToken: Ct));
            Assert.Equal("1.0.0", sor.Verzio);
            using var json = JsonDocument.Parse(sor.Json);
            Assert.Equal(feladatId, json.RootElement.GetProperty("KuldesFeladatId").GetInt32());
            Assert.True(json.RootElement.GetProperty("Rendben").GetBoolean());
            Assert.Equal(
                ["Adatbazis", "Deperson", "Dwh"],
                json.RootElement.GetProperty("Lepesek").EnumerateArray().Select(l => l.GetProperty("Nev").GetString()));
        }
    }

    [Fact]
    public async Task FR16_elerhetetlen_Deperson_es_documentId_nelkuli_DWH_lepes_hibas_a_DB_lepes_rendben()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db, "Kapcsolatteszt");
        await KuldesAsync(db, Megszakadt, "null");

        var eredmeny = await Futtatas(db, new Uri("http://127.0.0.1:1/")).FuttatAsync(feladatId, Ct);

        Assert.Equal([true, false, false], eredmeny.Lepesek.Select(l => l.Rendben));
        Assert.StartsWith("A Deperson nem érhető el (", eredmeny.Lepesek[1].Uzenet, StringComparison.Ordinal);
        Assert.Equal(DwhKapcsolatProba.NincsDokumentumUzenet, eredmeny.Lepesek[2].Uzenet);
        Assert.Empty(_dwh.DocumentIdk);
        Assert.False(eredmeny.Lezaras().Sikeres);
    }

    [Fact]
    public async Task FR16_NFR10_az_elerhetetlen_adatbazis_hibauzenete_nem_tartalmaz_titkot()
    {
        const string Jelszo = "Titkos-Jelszo-123";
        var proba = new SqlAdatbazisProba(new SqlDbKapcsolatGyar(
            $"Server=127.0.0.1,1;User Id=iparker_teszt;Password={Jelszo};Connect Timeout=2;TrustServerCertificate=True"));

        var eredmeny = await proba.ProbaAsync(Ct);

        Assert.False(eredmeny.Rendben);
        Assert.StartsWith("Az adatbázis nem érhető el (SQL-hiba ", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain(Jelszo, eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("iparker_teszt", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR16_SPEC944_sor_nelkuli_peldanynal_nincs_mentes()
    {
        var db = await _fixture.UjAdatbazisAsync(Ct);

        Assert.False(await new SqlKapcsolattesztRepository(new SqlDbKapcsolatGyar(db)).EredmenytMentAsync(Peldany, "{}", Ct));
    }

    private static MegszakadtKuldesLezaras Lezaras(string db)
    {
        var ido = new RogzitettIdo(_most);
        return new MegszakadtKuldesLezaras(new SqlKuldesLogRepository(new SqlDbKapcsolatGyar(db), new AllapotGep(ido), ido, _zona), new AllapotGep(ido));
    }

    private static async Task<int> FeladatAsync(string db, string tipus)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesFeladat (Tipus, Forras, Allapot, KeresIdopontja) OUTPUT INSERTED.Id VALUES (@Tipus, 'Kezi', 'Fut', SYSDATETIME())",
                new { Tipus = tipus },
                cancellationToken: Ct));
        }
    }

    private static async Task<int> KuldesAsync(string db, int statusz, string? documentId)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "INSERT INTO KuldesLog (IdoszakEleje, IdoszakVege, FolyamatStatuszId, UzenetAzonosito, FeladasAzonosito, AdatkorId) "
                + "OUTPUT INSERTED.Id VALUES ('2026-12-31', '2026-12-31', @Statusz, @Doc, @Feladas, @Adatkor)",
                new { Statusz = statusz, Doc = documentId, Feladas = Guid.Empty.ToString("D"), Adatkor = Szallas },
                cancellationToken: Ct));
        }
    }

    private static async Task<(int Allapot, int Esemenyek)> AllapotEsEsemenyekAsync(string db, int id)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.QuerySingleAsync<(int, int)>(new CommandDefinition(
                "SELECT FolyamatStatuszId, (SELECT COUNT(*) FROM KuldesLogEsemeny WHERE KuldesLogId = @id) FROM KuldesLog WHERE Id = @id",
                new { id },
                cancellationToken: Ct));
        }
    }

    private static Task SzivverestIrAsync(string db) =>
        new SqlWorkerAllapotRepository(new SqlDbKapcsolatGyar(db), _zona).FrissitAsync(
            new WorkerAllapotJelentes(Peldany, "TESZT", "1.0.0", _most, _most, null, _most.AddDays(30)),
            Ct);

    private KapcsolattesztFuttatas Futtatas(string db, Uri deperson)
    {
        var kapcsolat = new SqlDbKapcsolatGyar(db);
        return new KapcsolattesztFuttatas(
            [
                new SqlAdatbazisProba(kapcsolat),
                new HttpDepersonProba(_httpClient, new DepersonBeallitasok(deperson, TimeSpan.FromSeconds(10))),
                new DwhKapcsolatProba(new SqlKapcsolattesztRepository(kapcsolat), _dwh),
            ],
            new RogzitettIdo(_most),
            _zona);
    }

    private sealed class KamuDwh : IDwhStatusz
    {
        public StatuszValasz Valasz { get; set; } = new StatuszValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.Egyeb, null, "nem várt hívás"));

        public List<string> DocumentIdk { get; } = [];

        public Task<StatuszValasz> StatuszAsync(string documentId, CancellationToken cancellationToken)
        {
            DocumentIdk.Add(documentId);
            return Task.FromResult(Valasz);
        }

        public Task<HibanaploValasz> HibanaploAsync(string documentId, CancellationToken cancellationToken) =>
            throw new NotSupportedException("A kapcsolatteszt hibanaplót nem kér.");
    }
}

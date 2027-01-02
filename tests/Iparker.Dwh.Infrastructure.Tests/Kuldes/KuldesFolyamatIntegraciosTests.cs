using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Dapper;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Lanc;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Csomag;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Iparker.Dwh.Infrastructure.Kuldes;
using Iparker.Dwh.Infrastructure.Levalogatas;
using Iparker.Dwh.Infrastructure.Tests.Adatbazis;
using Microsoft.Data.SqlClient;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Iparker.Dwh.Infrastructure.Tests.Kuldes;

/// <summary>
/// A küldési folyamat végig (SPEC 9.4/3, T-3.6): valós MSSQL (leválogatás, <c>KuldesLog</c>, eseménynapló, csomagtár),
/// WireMock Deperson és valós tar.gz; a DWH helyett kamu feltöltő, mert a SOAP kliens a T-2.5-ben készül. Üres és nem
/// üres csomag mindkét adatkörre. A küldést módosító kézi típusok (T-3.11b, FR-11 – FR-14) a feladat-validáció
/// időszakával: pótló küldés, dry-run, újraküldés, lánc-újraindítás.
/// </summary>
[Collection(nameof(MsSqlGyujtemeny))]
[Trait("Category", "Integration")]
public sealed class KuldesFolyamatIntegraciosTests : IDisposable
{
    private const string ElozoChecksum = "0123456789abcdef0123456789abcdef";
    private const string NyersNev = "Minta Név";
    private const string Hash = "4f1c0a2b9d8e7f6a5b4c3d2e1f0a9b8c7d6e5f4a3b2c1d0e9f8a7b6c5d4e3f2a";

    // 2027-01-01 01:30 UTC = 02:30 Budapest; a küldendő időszak 2026-12-29 – 2026-12-31.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 1, 30, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    private readonly MsSqlFixture _fixture;
    private readonly WireMockServer _deperson = WireMockServer.Start();
    private readonly HttpClient _httpClient = new() { Timeout = Timeout.InfiniteTimeSpan };
    private readonly KamuFeltolto _feltolto = new();

    public KuldesFolyamatIntegraciosTests(MsSqlFixture fixture)
    {
        _fixture = fixture;

        // A fake Deperson a nyers nevet hash-re cseréli, a többit változatlanul adja vissza (7.2, 0.21).
        _deperson.Given(Request.Create().WithPath("/api/v1/depersonfile/*").UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(200)
                .WithHeader("Content-Type", "text/csv")
                .WithBody(req => req.Body!.Replace(NyersNev, Hash, StringComparison.Ordinal) + "\n"));
    }

    public static TheoryData<string> Adatkorok => ["szallas", "uzlet"];

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose()
    {
        _httpClient.Dispose();
        _deperson.Stop();
        _deperson.Dispose();
    }

    [Theory]
    [MemberData(nameof(Adatkorok))]
    public async Task FR01_BR30_nem_ures_csomag_vegig_deperszonalizalva_a_csomagtarba_es_3_allapotba(string kod)
    {
        var adatkor = Adatkor(kod);
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);
        var allomany = await AdatsortBeszurAsync(db, adatkor);

        var eredmeny = await Folyamat(db).NapiAsync(adatkor, feladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.False(eredmeny.Ures);
        Assert.Equal($"iparker_{kod}_735638_735638_20261229_20261231.tar.gz", eredmeny.Csomagnev);

        // KuldesCsomag: a feltöltött bájtok, a checksum erre az előző sikeresre épül (BR-30, BR-32).
        var csomag = Assert.Single(await CsomagokAsync(db));
        var (metaadat, tartalom) = Assert.Single(_feltolto.Hivasok);
        Assert.Equal(csomag.Tartalom, tartalom!.Value.ToArray());
        Assert.Equal((eredmeny.KuldesLogId, feladatId, eredmeny.Csomagnev, csomag.Tartalom.Length), (csomag.KuldesLogId, csomag.KuldesFeladatId, csomag.Fajlnev, csomag.Meret));
        Assert.Equal(new DateTime(2027, 1, 1, 2, 30, 0), csomag.Letrehozva);
        var checksum = ChecksumLanc.Szamol(ElozoChecksum, csomag.Tartalom);
        Assert.Equal(checksum, metaadat.Checksum);

        var kuldes = await KuldesAsync(db, eredmeny.KuldesLogId!.Value);
        Assert.Equal((FolyamatStatusz.Feltoltve, checksum, false, "DOC-1", 60), (kuldes.FolyamatStatuszId, kuldes.Checksum, kuldes.Ures, kuldes.UzenetAzonosito, kuldes.VarakozasiIdo));
        Assert.Equal(metaadat.FeladasAzonosito.ToString("D"), kuldes.FeladasAzonosito, ignoreCase: true);
        Assert.Equal([(null, 1), (1, 2), (2, 3)], await EsemenyekAsync(db, kuldes.Id));

        // A csomag tartalma: minden .dat és egy napló, könyvtár nélkül; a deperszonalizált mezőben a hash (BR-50, BR-09a).
        var fajlok = Kibont(csomag.Tartalom);
        Assert.Equal(adatkor.Allomanyok.Count + 1, fajlok.Count);
        var dat = fajlok[$"iparker_{kod}_735638_{allomany.Nev}_735638_20261229_20261231.dat"];
        Assert.Contains(Hash, dat, StringComparison.Ordinal);
        Assert.DoesNotContain(NyersNev, string.Concat(fajlok.Values), StringComparison.Ordinal);
        Assert.Contains($"iparker_{kod}_735638_{allomany.Nev}_735638_20261229_20261231|2026-12-29|2026-12-31|1", fajlok[$"iparker_{kod}_735638_naplo_735638_20261229_20261231.log"], StringComparison.Ordinal);

        var keres = Assert.Single(_deperson.LogEntries).RequestMessage;
        Assert.Equal($"/api/v1/depersonfile/FPH_{allomany.Nev}_20270101", keres!.Path);
    }

    [Theory]
    [MemberData(nameof(Adatkorok))]
    public async Task FR02_BR21_BR22_ures_csomag_vegig_tar_gz_es_Deperson_nelkul_a_lanc_nem_lep(string kod)
    {
        var adatkor = Adatkor(kod);
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);

        var eredmeny = await Folyamat(db).NapiAsync(adatkor, feladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.True(eredmeny.Ures);
        Assert.Empty(await CsomagokAsync(db));
        Assert.Empty(_deperson.LogEntries);

        var (metaadat, tartalom) = Assert.Single(_feltolto.Hivasok);
        Assert.Null(tartalom);
        Assert.Null(metaadat.Checksum);

        var kuldes = await KuldesAsync(db, eredmeny.KuldesLogId!.Value);
        Assert.Equal((FolyamatStatusz.Feltoltve, ElozoChecksum, true), (kuldes.FolyamatStatuszId, kuldes.Checksum, kuldes.Ures));
    }

    [Fact]
    public async Task BR57_a_valasz_nelkuli_feltoltes_903_es_ERRORS_sor_a_kuldeshez_kotve()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);
        _feltolto.Eredmeny = new FeltoltesEredmeny.Bizonytalan("időtúllépés");

        var eredmeny = await Folyamat(db).NapiAsync(adatkor, feladatId, Ct);

        var kuldes = await KuldesAsync(db, eredmeny.KuldesLogId!.Value);
        Assert.Equal(FolyamatStatusz.Bizonytalan, kuldes.FolyamatStatuszId);
        Assert.Equal([(null, 1), (1, 2), (2, 903)], await EsemenyekAsync(db, kuldes.Id));
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var lekerdezes = new CommandDefinition("SELECT COUNT(*) FROM ERRORS WHERE KuldesLogId = @Id", new { kuldes.Id }, cancellationToken: Ct);
            Assert.Equal(1, await kapcsolat.ExecuteScalarAsync<int>(lekerdezes));
        }
    }

    [Fact]
    public async Task FR11_a_potlo_kuldes_a_validacio_szerinti_BR10_idoszakra_kuld_es_3_allapotba_jut()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);
        await AdatsortBeszurAsync(db, adatkor);

        var idoszak = await ValidaltIdoszakAsync(db, new FeladatKeres(FeladatTipus.PotloKuldes, FeladatForras.Kezi, adatkor.AdatkorId));
        var eredmeny = await Folyamat(db).KuldAsync(adatkor, idoszak, feladatId, Ct);

        Assert.Equal(new KuldesiIdoszak(new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 31)), idoszak);
        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        var csomag = Assert.Single(await CsomagokAsync(db));
        var kuldes = await KuldesAsync(db, eredmeny.KuldesLogId!.Value);
        Assert.Equal((FolyamatStatusz.Feltoltve, ChecksumLanc.Szamol(ElozoChecksum, csomag.Tartalom)), (kuldes.FolyamatStatuszId, kuldes.Checksum));
        Assert.Equal([(null, 1), (1, 2), (2, 3)], await EsemenyekAsync(db, kuldes.Id));
    }

    [Fact]
    public async Task FR12_a_dry_run_nem_modositja_a_KuldesLogot_a_csomag_kuldes_nelkul_a_csomagtarba_kerul()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);
        var allomany = await AdatsortBeszurAsync(db, adatkor);
        var elotte = await KuldesiTablakAsync(db);

        var idoszak = await ValidaltIdoszakAsync(db, new FeladatKeres(FeladatTipus.DryRun, FeladatForras.Kezi, adatkor.AdatkorId));
        var eredmeny = await Folyamat(db).DryRunAsync(adatkor, idoszak, feladatId, Ct);

        Assert.Equal(DryRunKimenet.Kesz, eredmeny.Kimenet);
        Assert.Equal(elotte, await KuldesiTablakAsync(db));
        Assert.Empty(_feltolto.Hivasok);

        // A csomag KuldesLogId nélkül, deperszonalizálva (FR-12, BR-50).
        var csomag = Assert.Single(await CsomagokAsync(db));
        Assert.Equal((null, feladatId, "iparker_szallas_735638_735638_20261229_20261231.tar.gz"), (csomag.KuldesLogId, csomag.KuldesFeladatId, csomag.Fajlnev));
        Assert.Equal(csomag.Meret, eredmeny.Meret);
        var dat = Kibont(csomag.Tartalom)[$"iparker_szallas_735638_{allomany.Nev}_735638_20261229_20261231.dat"];
        Assert.Contains(Hash, dat, StringComparison.Ordinal);
        Assert.DoesNotContain(NyersNev, dat, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR13_BR40_az_ujrakuldes_az_utolso_sikeres_idoszakat_kuldi_sorszam_1_utotag_csak_a_csomagneven()
    {
        var adatkor = AdatkorLeirok.Szallas;
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);
        var allomany = await AdatsortBeszurAsync(db, adatkor, new DateTime(2026, 12, 28, 23, 59, 59, 997));

        var idoszak = await ValidaltIdoszakAsync(db, new FeladatKeres(FeladatTipus.Ujrakuldes, FeladatForras.Kezi, adatkor.AdatkorId, Indoklas: "a DWH kérte"));
        var eredmeny = await Folyamat(db).KuldAsync(adatkor, idoszak, feladatId, Ct);

        Assert.Equal(new KuldesiIdoszak(new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28)), idoszak);
        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.Equal("iparker_szallas_735638_735638_20261228_20261228_1.tar.gz", eredmeny.Csomagnev);

        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorszam = await kapcsolat.ExecuteScalarAsync<int>(new CommandDefinition(
                "SELECT KuldesSorszama FROM KuldesLog WHERE Id = @Id",
                new { Id = eredmeny.KuldesLogId },
                cancellationToken: Ct));
            Assert.Equal(1, sorszam);
        }

        // A teljes csomag megy újra, az állománynevek utótag nélkül (BR-40); a checksum az ismételt küldés alapjára épül (BR-41).
        var csomag = Assert.Single(await CsomagokAsync(db));
        var fajlok = Kibont(csomag.Tartalom);
        Assert.Equal(adatkor.Allomanyok.Count + 1, fajlok.Count);
        Assert.Contains($"iparker_szallas_735638_{allomany.Nev}_735638_20261228_20261228.dat", fajlok.Keys);
        Assert.All(fajlok.Keys, n => Assert.DoesNotContain("_1.", n, StringComparison.Ordinal));
        Assert.Equal(ChecksumLanc.Szamol(ElozoChecksum, csomag.Tartalom), Assert.Single(_feltolto.Hivasok).Metaadat.Checksum);
    }

    [Fact]
    public async Task FR14_BR33_a_lanc_ujrainditas_azonnal_kuld_a_checksum_a_lanckezdore_epul()
    {
        var adatkor = AdatkorLeirok.Uzlet;
        var db = await _fixture.UjAdatbazisAsync(Ct);
        var feladatId = await FeladatAsync(db);
        await ElozoSikeresAsync(db, adatkor.AdatkorId);
        await AdatsortBeszurAsync(db, adatkor);

        var idoszak = await ValidaltIdoszakAsync(db, new FeladatKeres(FeladatTipus.LancUjrainditas, FeladatForras.Kezi, adatkor.AdatkorId, Indoklas: "22-es hiba, a DWH supporttal egyeztetve"));
        var eredmeny = await Folyamat(db).LancUjrainditasAsync(adatkor, idoszak, feladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        var csomag = Assert.Single(await CsomagokAsync(db));
        var checksum = ChecksumLanc.Szamol(ChecksumLanc.LancKezdo, csomag.Tartalom);
        Assert.Equal(checksum, Assert.Single(_feltolto.Hivasok).Metaadat.Checksum);
        Assert.Equal(checksum, (await KuldesAsync(db, eredmeny.KuldesLogId!.Value)).Checksum);

        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var uzenet = await kapcsolat.ExecuteScalarAsync<string>(new CommandDefinition(
                "SELECT Uzenet FROM KuldesLogEsemeny WHERE KuldesLogId = @Id AND UjStatusz = 2",
                new { Id = eredmeny.KuldesLogId },
                cancellationToken: Ct));
            Assert.Contains("BR-33", uzenet, StringComparison.Ordinal);
        }
    }

    private static AdatkorLeiro Adatkor(string kod) => AdatkorLeirok.Osszes.Single(a => a.Kod == kod);

    // A feladat-validáció (FR-19) a valós repó küldéslistáján, ahogy a feladatfeldolgozó újravalidál; a tegnap 2026-12-31.
    private static async Task<KuldesiIdoszak> ValidaltIdoszakAsync(string db, FeladatKeres keres)
    {
        var ido = new RogzitettIdo(_most);
        var repo = new SqlKuldesLogRepository(new SqlDbKapcsolatGyar(db), new AllapotGep(ido), ido, _zona);
        var kuldesek = await repo.FeladatKuldesekAsync(keres.AdatkorId, Ct);
        var eredmeny = FeladatValidacio.Ellenoriz(keres, kuldesek, new DateOnly(2026, 12, 31));
        return Assert.IsType<FeladatValidacioEredmeny.Ervenyes>(eredmeny).Idoszak!.Value;
    }

    // A küldési táblák teljes tartalma JSON-ként: a dry-run előtti és utáni állapot összevetéséhez.
    private static async Task<(string? KuldesLog, string? Esemenyek)> KuldesiTablakAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var kuldesLog = await kapcsolat.ExecuteScalarAsync<string>(new CommandDefinition("SELECT * FROM KuldesLog ORDER BY Id FOR JSON PATH", cancellationToken: Ct));
            var esemenyek = await kapcsolat.ExecuteScalarAsync<string>(new CommandDefinition("SELECT * FROM KuldesLogEsemeny ORDER BY Id FOR JSON PATH", cancellationToken: Ct));
            return (kuldesLog, esemenyek);
        }
    }

    // Deperszonalizálandó állomány saját forrástáblával és szűrés nélkül: a sor csak ebbe az állományba kerül.
    private static AllomanyLeiro AdatsorosAllomany(AdatkorLeiro adatkor) =>
        adatkor.Allomanyok.First(a =>
            a.Deperszonalizalando
            && a.Forras.Feltetelek.Count == 0
            && AdatkorLeirok.Osszes.SelectMany(x => x.Allomanyok).Count(x => x.Forras.Tabla == a.Forras.Tabla) == 1);

    // A teszt-séma forrásoszlopai szövegesek (TesztSema): a kulcs és a deperszonalizálandó mezők kapnak értéket, a többi NULL.
    private static async Task<AllomanyLeiro> AdatsortBeszurAsync(string db, AdatkorLeiro adatkor, DateTime? modositva = null)
    {
        var allomany = AdatsorosAllomany(adatkor);
        var ertekek = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
        {
            [allomany.Forras.DeltaOszlop] = modositva ?? new DateTime(2026, 12, 30, 10, 0, 0),
        };
        foreach (var oszlop in allomany.Oszlopok)
        {
            if (oszlop.Forras is DbOszlopForras forras && (oszlop.ElsodlegesKulcs || oszlop.DeperszonEljaras is not null))
            {
                ertekek[forras.Oszlop] = oszlop.ElsodlegesKulcs ? "1" : NyersNev;
            }
        }

        await TesztSorok.BeszurAsync(db, allomany.Forras.Tabla, ertekek, Ct);
        return allomany;
    }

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

    private static Task ElozoSikeresAsync(string db, int adatkorId) =>
        TesztSorok.BeszurAsync(
            db,
            "KuldesLog",
            new Dictionary<string, object?>
            {
                ["IdoszakEleje"] = new DateTime(2026, 12, 28),
                ["IdoszakVege"] = new DateTime(2026, 12, 28),
                ["KuldesSorszama"] = 0,
                ["Checksum"] = ElozoChecksum,
                ["FolyamatStatuszId"] = FolyamatStatusz.Sikeres,
                ["FeladasAzonosito"] = Guid.NewGuid().ToString("D"),
                ["AdatkorId"] = adatkorId,
            },
            Ct);

    private static async Task<IReadOnlyList<CsomagSor>> CsomagokAsync(string db)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<CsomagSor>(new CommandDefinition(
                "SELECT KuldesLogId, KuldesFeladatId, Fajlnev, Tartalom, Meret, Letrehozva FROM KuldesCsomag ORDER BY Id",
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private static async Task<KuldesSor> KuldesAsync(string db, int id)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            return await kapcsolat.QuerySingleAsync<KuldesSor>(new CommandDefinition(
                "SELECT Id, FolyamatStatuszId, Checksum, Ures, UzenetAzonosito, VarakozasiIdo, FeladasAzonosito FROM KuldesLog WHERE Id = @id",
                new { id },
                cancellationToken: Ct));
        }
    }

    private static async Task<IReadOnlyList<(int? Regi, int Uj)>> EsemenyekAsync(string db, int kuldesLogId)
    {
        var kapcsolat = new SqlConnection(db);
        await using (kapcsolat.ConfigureAwait(false))
        {
            var sorok = await kapcsolat.QueryAsync<(int?, int)>(new CommandDefinition(
                "SELECT RegiStatusz, UjStatusz FROM KuldesLogEsemeny WHERE KuldesLogId = @kuldesLogId ORDER BY Id",
                new { kuldesLogId },
                cancellationToken: Ct));
            return [.. sorok];
        }
    }

    private static Dictionary<string, string> Kibont(byte[] tarGz)
    {
        var fajlok = new Dictionary<string, string>(StringComparer.Ordinal);
        using var gzip = new GZipStream(new MemoryStream(tarGz), CompressionMode.Decompress);
        using var tar = new TarReader(gzip);
        while (tar.GetNextEntry() is { } bejegyzes)
        {
            Assert.Equal(TarEntryType.RegularFile, bejegyzes.EntryType);
            Assert.DoesNotContain('/', bejegyzes.Name);
            using var olvaso = new StreamReader(bejegyzes.DataStream!, Encoding.UTF8);
            fajlok.Add(bejegyzes.Name, olvaso.ReadToEnd());
        }

        return fajlok;
    }

    private KuldesFolyamat Folyamat(string db)
    {
        var ido = new RogzitettIdo(_most);
        var kapcsolat = new SqlDbKapcsolatGyar(db);
        return new KuldesFolyamat(
            new SqlKuldesLogRepository(kapcsolat, new AllapotGep(ido), ido, _zona),
            new SqlLevalogato(kapcsolat),
            new HttpDeperson(_httpClient, new DepersonBeallitasok(new Uri(_deperson.Url!), TimeSpan.FromSeconds(10))),
            new TarGzIro(),
            new SqlCsomagtar(kapcsolat, ido, _zona),
            _feltolto,
            new SqlHibaNaplo(kapcsolat, ido, _zona),
            new TiltottStatusz(),
            new KuldesBeallitasok("735638", "735638", "1.0", "1.0.622.0"),
            ido,
            _zona);
    }

    private sealed record CsomagSor(int? KuldesLogId, int KuldesFeladatId, string Fajlnev, byte[] Tartalom, int Meret, DateTime Letrehozva);

    private sealed record KuldesSor(int Id, int FolyamatStatuszId, string? Checksum, bool Ures, string? UzenetAzonosito, int? VarakozasiIdo, string FeladasAzonosito);

    // Ezekben az esetekben nincs függő küldés; a BR-51 státuszlekérdezés a StatuszLekerdezesIntegraciosTests-ben.
    private sealed class TiltottStatusz : IStatuszLekerdezes
    {
        public Task<StatuszLekerdezesEredmeny> LekerdezAsync(FeladatKuldes kuldes, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<IReadOnlyList<StatuszLekerdezesEredmeny>> FuggoketAsync(int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<StatuszLekerdezesEredmeny?> EgyetAsync(int kuldesLogId, int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class KamuFeltolto : IDwhFeltolto
    {
        public List<(FeltoltesMetaadat Metaadat, ReadOnlyMemory<byte>? Tartalom)> Hivasok { get; } = [];

        public FeltoltesEredmeny Eredmeny { get; set; } = new FeltoltesEredmeny.Atvett("DOC-1", 60);

        public Task<FeltoltesEredmeny> FeltoltAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken)
        {
            Hivasok.Add((metaadat, tartalom));
            return Task.FromResult(Eredmeny);
        }
    }
}

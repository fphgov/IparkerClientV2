using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Csomag;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Levalogatas;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Worker.Feldolgozas;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A <c>NapiKuldes</c> és a <c>PotloKuldes</c> végrehajtója (FR-01, FR-11): az adatkörök köre, a naplóesemények (NFR-30)
/// és a feladat lezárása. A folyamat részletei a Core és az Infrastructure tesztjeiben.
/// </summary>
public sealed class KuldesVegrehajtoTests : IDisposable
{
    // 2027-01-01 01:30 UTC = 02:30 Budapest; a tegnap 2026-12-31.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 1, 30, 0, TimeSpan.Zero);
    private static readonly KuldesiIdoszak _naprakesz = new(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31));

    private readonly KamuKuldesek _kuldesek = new();
    private readonly ListaNaplo _naplo = new();
    private readonly ILoggerFactory _naploGyar;

    public KuldesVegrehajtoTests()
    {
        _naploGyar = LoggerFactory.Create(b => b.AddProvider(_naplo));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _naploGyar.Dispose();

    [Fact]
    public async Task FR01_adatkor_nelkul_mindket_adatkor_fut_es_adatkoronkent_egy_esemeny_keszul()
    {
        _kuldesek.Kuldesek.Add(new FeladatKuldes(1, AdatkorLeirok.Szallas.AdatkorId, _naprakesz, FolyamatStatusz.Sikeres));
        _kuldesek.Kuldesek.Add(new FeladatKuldes(2, AdatkorLeirok.Uzlet.AdatkorId, _naprakesz, FolyamatStatusz.Sikeres));

        var lezaras = await Napi().VegrehajtAsync(Feladat(FeladatTipus.NapiKuldes, FeladatForras.Utemezett), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal([AdatkorLeirok.Szallas.AdatkorId, AdatkorLeirok.Uzlet.AdatkorId], _kuldesek.KertAdatkorok);
        Assert.Equal([KuldesEsemenyek.Naprakesz, KuldesEsemenyek.Naprakesz], _naplo.Bejegyzesek.Select(b => b.Esemeny));
        Assert.All(_naplo.Bejegyzesek, b => Assert.Contains("KuldesFeladatId 9", b.Uzenet, StringComparison.Ordinal));
    }

    [Fact]
    public async Task FR01_megadott_adatkornel_csak_az_fut()
    {
        _kuldesek.Kuldesek.Add(new FeladatKuldes(2, AdatkorLeirok.Uzlet.AdatkorId, _naprakesz, FolyamatStatusz.Sikeres));

        await Napi().VegrehajtAsync(Feladat(FeladatTipus.NapiKuldes, FeladatForras.Utemezett, AdatkorLeirok.Uzlet.AdatkorId), Ct);

        Assert.Equal([AdatkorLeirok.Uzlet.AdatkorId], _kuldesek.KertAdatkorok);
    }

    [Fact]
    public async Task BR13_a_blokkolt_adatkor_Error_riasztasi_pont_es_a_feladat_hibas_a_masik_adatkor_ettol_fut()
    {
        _kuldesek.Kuldesek.Add(new FeladatKuldes(2, AdatkorLeirok.Uzlet.AdatkorId, _naprakesz, FolyamatStatusz.Sikeres));

        var lezaras = await Napi().VegrehajtAsync(Feladat(FeladatTipus.NapiKuldes, FeladatForras.Utemezett), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Contains(nameof(FeladatHibaOka.NincsSikeresKuldes), lezaras.Uzenet, StringComparison.Ordinal);
        Assert.Equal(
            [(LogLevel.Error, KuldesEsemenyek.Blokkolt), (LogLevel.Information, KuldesEsemenyek.Naprakesz)],
            _naplo.Bejegyzesek.Select(b => (b.Szint, b.Esemeny)));
    }

    [Fact]
    public async Task FR11_a_potlo_kuldes_a_szamolt_idoszakra_kuld_es_a_feltoltest_naplozza()
    {
        var idoszak = new KuldesiIdoszak(new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 31));
        var feladat = Feladat(FeladatTipus.PotloKuldes, FeladatForras.Kezi, AdatkorLeirok.Szallas.AdatkorId) with { Idoszak = idoszak };

        var lezaras = await Potlo().VegrehajtAsync(feladat, Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(KamuKuldesek.UjId, lezaras.KuldesLogId);
        Assert.Equal(idoszak, _kuldesek.Letrehozott!.Idoszak);
        var bejegyzes = Assert.Single(_naplo.Bejegyzesek);
        Assert.Equal((LogLevel.Information, KuldesEsemenyek.Feltoltve), (bejegyzes.Szint, bejegyzes.Esemeny));
        Assert.Contains("DocumentId DOC-1", bejegyzes.Uzenet, StringComparison.Ordinal);
        Assert.Contains("KuldesLogId " + KamuKuldesek.UjId, bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR19_a_potlo_kuldes_idoszak_nelkul_programhiba()
    {
        var feladat = Feladat(FeladatTipus.PotloKuldes, FeladatForras.Kezi, AdatkorLeirok.Szallas.AdatkorId);

        await Assert.ThrowsAsync<ArgumentException>(() => Potlo().VegrehajtAsync(feladat, Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => Potlo().VegrehajtAsync(Feladat(FeladatTipus.PotloKuldes, FeladatForras.Kezi) with { Idoszak = _naprakesz }, Ct));
    }

    [Fact]
    public async Task BR51_a_kuldes_elotti_statuszlekerdezes_is_naplozodik_a_kuldes_esemenye_elott()
    {
        _kuldesek.Kuldesek.Add(new FeladatKuldes(2, AdatkorLeirok.Uzlet.AdatkorId, _naprakesz, FolyamatStatusz.Feltoltve, "DOC-7"));

        var lezaras = await Napi().VegrehajtAsync(Feladat(FeladatTipus.NapiKuldes, FeladatForras.Utemezett, AdatkorLeirok.Uzlet.AdatkorId), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(
            [(LogLevel.Information, StatuszEsemenyek.Lezarult), (LogLevel.Information, KuldesEsemenyek.Naprakesz)],
            _naplo.Bejegyzesek.Select(b => (b.Szint, b.Esemeny)));
        Assert.Contains("DocumentId DOC-7", _naplo.Bejegyzesek[0].Uzenet, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(AdatkorKuldesKimenet.FuggoMiattKihagyva, LogLevel.Information, KuldesEsemenyek.FuggoMiattKihagyva)]
    [InlineData(AdatkorKuldesKimenet.Sikertelen, LogLevel.Error, KuldesEsemenyek.Sikertelen)]
    [InlineData(AdatkorKuldesKimenet.Bizonytalan, LogLevel.Warning, KuldesEsemenyek.Bizonytalan)]
    [InlineData(AdatkorKuldesKimenet.Megszakadt, LogLevel.Error, KuldesEsemenyek.Megszakadt)]
    [InlineData(AdatkorKuldesKimenet.MarLetezik, LogLevel.Error, KuldesEsemenyek.MarLetezik)]
    [InlineData(AdatkorKuldesKimenet.CsomagnevUtkozes, LogLevel.Error, KuldesEsemenyek.CsomagnevUtkozes)]
    public void NFR30_a_kimenet_eseme_es_szintje_stabil(AdatkorKuldesKimenet kimenet, LogLevel szint, int esemeny)
    {
        KuldesEsemenyek.Naploz(_naplo, 9, new AdatkorKuldesEredmeny("szallas", kimenet, "ok", KuldesLogId: 5, FeladasAzonosito: Guid.Empty));

        var bejegyzes = Assert.Single(_naplo.Bejegyzesek);
        Assert.Equal((szint, esemeny), (bejegyzes.Szint, bejegyzes.Esemeny));
        Assert.Contains("szallas", bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    private static VegrehajtandoFeladat Feladat(FeladatTipus tipus, FeladatForras forras, int? adatkorId = null) =>
        new(9, new FeladatKeres(tipus, forras, adatkorId), null);

    private NapiKuldesVegrehajto Napi() => new(Folyamat(), _naploGyar.CreateLogger<NapiKuldesVegrehajto>());

    private PotloKuldesVegrehajto Potlo() => new(Folyamat(), _naploGyar.CreateLogger<PotloKuldesVegrehajto>());

    // Üres leválogatás: üres csomag, amelyet a kamu DWH átvesz (BR-21).
    private KuldesFolyamat Folyamat() => new(
        _kuldesek,
        new UresLevalogato(),
        new TiltottDeperson(),
        new TiltottTarGz(),
        new TiltottCsomagtar(),
        new AtvevoFeltolto(),
        new TiltottHibaNaplo(),
        new KamuStatusz(_kuldesek),
        new KuldesBeallitasok("735638", "735638", "1.0", "1.0.622.0"),
        new FakeTimeProvider(_most),
        TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest"));

    private sealed class KamuKuldesek : IKuldesLogRepository
    {
        public const int UjId = 321;

        public List<FeladatKuldes> Kuldesek { get; } = [];

        public List<int?> KertAdatkorok { get; } = [];

        public UjKuldesLog? Letrehozott { get; private set; }

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken)
        {
            KertAdatkorok.Add(adatkorId);
            return Task.FromResult<IReadOnlyList<FeladatKuldes>>([.. Kuldesek.Where(k => k.AdatkorId == adatkorId)]);
        }

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => Task.FromResult<KuldesLog?>(null);

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<int>>([]);

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken)
        {
            Letrehozott = kuldes;
            return Task.FromResult(UjId);
        }

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class UresLevalogato : ILevalogato
    {
        public Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> LevalogatAsync(AllomanyLeiro allomany, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<IReadOnlyDictionary<string, object?>>>([]);
    }

    private sealed class TiltottDeperson : IDeperson
    {
        public Task<string> DeperszonalizalAsync(AllomanyLeiro allomany, string tartalom, string csomagMappa, DateOnly futasNapja, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class TiltottTarGz : ITarGzIro
    {
        public byte[] Ir(IReadOnlyList<CsomagAllomany> allomanyok, DateTimeOffset idopont) => throw new NotSupportedException();
    }

    private sealed class TiltottCsomagtar : ICsomagtar
    {
        public Task MentAsync(int? kuldesLogId, int kuldesFeladatId, string fajlnev, ReadOnlyMemory<byte> tartalom, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class AtvevoFeltolto : IDwhFeltolto
    {
        public Task<FeltoltesEredmeny> FeltoltAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken) =>
            Task.FromResult<FeltoltesEredmeny>(new FeltoltesEredmeny.Atvett("DOC-1", null));
    }

    // A függő küldést a DWH sikeresnek jelzi (BR-51).
    private sealed class KamuStatusz(KamuKuldesek kuldesek) : IStatuszLekerdezes
    {
        public Task<StatuszLekerdezesEredmeny> LekerdezAsync(FeladatKuldes kuldes, int kuldesFeladatId, CancellationToken cancellationToken)
        {
            var i = kuldesek.Kuldesek.FindIndex(k => k.KuldesLogId == kuldes.KuldesLogId);
            kuldesek.Kuldesek[i] = kuldes with { FolyamatStatuszId = FolyamatStatusz.Sikeres };
            return Task.FromResult(new StatuszLekerdezesEredmeny(
                kuldes.KuldesLogId, "UZLET", kuldes.UzenetAzonosito, StatuszLekerdezesKimenet.Lezarult, kuldes.FolyamatStatuszId, FolyamatStatusz.Sikeres, "DWH-státusz: 50"));
        }

        public Task<IReadOnlyList<StatuszLekerdezesEredmeny>> FuggoketAsync(int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<StatuszLekerdezesEredmeny?> EgyetAsync(int kuldesLogId, int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class TiltottHibaNaplo : IHibaNaplo
    {
        public Task RogzitAsync(HibaBejegyzes bejegyzes, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Worker.Feldolgozas;
using Microsoft.Extensions.Logging;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A <c>StatuszLekerdezes</c> végrehajtója (FR-03, FR-46): az esti lekérdezés köre, a naplóesemények (NFR-30) és a
/// feladat lezárása. A lekérdezés részletei a Core és az Infrastructure tesztjeiben.
/// </summary>
public sealed class StatuszVegrehajtoTests : IDisposable
{
    private readonly KamuStatusz _statusz = new();
    private readonly ListaNaplo _naplo = new();
    private readonly ILoggerFactory _naploGyar;

    public StatuszVegrehajtoTests()
    {
        _naploGyar = LoggerFactory.Create(b => b.AddProvider(_naplo));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _naploGyar.Dispose();

    [Fact]
    public async Task FR03_fuggo_kuldes_nelkul_a_feladat_kesz_esemeny_nelkul()
    {
        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(FeladatForras.Utemezett), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(StatuszLekerdezesEredmeny.NincsFuggoUzenet, lezaras.Uzenet);
        Assert.Empty(_naplo.Bejegyzesek);
        Assert.Equal([(null, 9)], _statusz.Hivasok);
    }

    [Fact]
    public async Task FR46_az_esti_lekerdezes_utan_is_fuggo_kuldes_Warning_a_tobbi_a_kimenet_szerint()
    {
        _statusz.Eredmenyek.AddRange(
        [
            Eredmeny(11, StatuszLekerdezesKimenet.Lezarult, Sikeres),
            Eredmeny(12, StatuszLekerdezesKimenet.Fuggo, Core.Allapot.FolyamatStatusz.Feldolgozas),
            Eredmeny(13, StatuszLekerdezesKimenet.DwhHiba, CsomagHibas, HibanaploKimenet.NincsNaplo),
        ]);

        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(FeladatForras.Utemezett, adatkorId: 3), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal([(3, 9)], _statusz.Hivasok);
        Assert.Equal(
            [
                (LogLevel.Information, StatuszEsemenyek.Lezarult),
                (LogLevel.Information, StatuszEsemenyek.Fuggo),
                (LogLevel.Error, StatuszEsemenyek.DwhHiba),
                (LogLevel.Warning, StatuszEsemenyek.EsteIsFuggo),
            ],
            _naplo.Bejegyzesek.Select(b => (b.Szint, b.Esemeny)));
        Assert.Contains("KuldesLogId 12", _naplo.Bejegyzesek[^1].Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR10_kezi_lekerdezesnel_nincs_FR46_esemeny()
    {
        _statusz.Eredmenyek.Add(Eredmeny(12, StatuszLekerdezesKimenet.Fuggo, Feltoltve));

        await Vegrehajto().VegrehajtAsync(Feladat(FeladatForras.Kezi, adatkorId: 3), Ct);

        Assert.Equal([StatuszEsemenyek.Fuggo], _naplo.Bejegyzesek.Select(b => b.Esemeny));
    }

    [Fact]
    public async Task FR10_egy_megadott_kuldes_lekerdezese_csak_azt_a_kuldest_kerdezi_FR46_esemeny_nelkul()
    {
        _statusz.Egy = Eredmeny(12, StatuszLekerdezesKimenet.Lezarult, Sikeres);
        var feladat = new VegrehajtandoFeladat(9, new FeladatKeres(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, AdatkorId: 3, KuldesLogId: 12), null);

        var lezaras = await Vegrehajto().VegrehajtAsync(feladat, Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(12, lezaras.KuldesLogId);
        Assert.Empty(_statusz.Hivasok);
        Assert.Equal([(12, (int?)3, 9)], _statusz.EgyHivasok);
        Assert.Equal([StatuszEsemenyek.Lezarult], _naplo.Bejegyzesek.Select(b => b.Esemeny));
    }

    [Fact]
    public async Task FR10_ha_a_megadott_kuldes_vegrehajtaskor_mar_nem_fuggo_a_feladat_hibas()
    {
        var feladat = new VegrehajtandoFeladat(9, new FeladatKeres(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, KuldesLogId: 12), null);

        var lezaras = await Vegrehajto().VegrehajtAsync(feladat, Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Equal((StatuszLekerdezesVegrehajto.NemFuggoUzenet, (int?)12), (lezaras.Uzenet, lezaras.KuldesLogId));
        Assert.Empty(_naplo.Bejegyzesek);
    }

    [Theory]
    [InlineData(StatuszLekerdezesKimenet.NemSikerult, LogLevel.Warning, StatuszEsemenyek.NemSikerult)]
    [InlineData(StatuszLekerdezesKimenet.NincsDokumentumAzonosito, LogLevel.Error, StatuszEsemenyek.NincsDokumentumAzonosito)]
    public async Task NFR30_a_sikertelen_lekerdezes_esemenye_stabil_es_a_feladat_hibas(StatuszLekerdezesKimenet kimenet, LogLevel szint, int esemeny)
    {
        _statusz.Eredmenyek.Add(Eredmeny(12, kimenet, Feltoltve));

        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(FeladatForras.Kezi), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Equal(12, lezaras.KuldesLogId);
        Assert.Equal((szint, esemeny), (_naplo.Bejegyzesek[0].Szint, _naplo.Bejegyzesek[0].Esemeny));
    }

    [Fact]
    public async Task FR04_a_hibanaplo_sikertelen_letoltese_kulon_Warning()
    {
        _statusz.Eredmenyek.Add(Eredmeny(13, StatuszLekerdezesKimenet.DwhHiba, CsomagHibas, HibanaploKimenet.NemSikerult));

        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(FeladatForras.Kezi), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Equal(
            [(LogLevel.Error, StatuszEsemenyek.DwhHiba), (LogLevel.Warning, StatuszEsemenyek.HibanaploSikertelen)],
            _naplo.Bejegyzesek.Select(b => (b.Szint, b.Esemeny)));
    }

    [Theory]
    [InlineData(EgyeztetesKimenet.Javitva, LogLevel.Warning, EgyeztetesEsemenyek.Javitva)]
    [InlineData(EgyeztetesKimenet.NincsTeendo, LogLevel.Warning, EgyeztetesEsemenyek.NincsTeendo)]
    [InlineData(EgyeztetesKimenet.Blokkolt, LogLevel.Error, EgyeztetesEsemenyek.Blokkolt)]
    [InlineData(EgyeztetesKimenet.NincsIntervallum, LogLevel.Warning, EgyeztetesEsemenyek.NincsIntervallum)]
    public async Task FR08_NFR30_az_egyeztetes_kimenete_a_DwhHiba_utan_sajat_stabil_esemennyel(EgyeztetesKimenet kimenet, LogLevel szint, int esemeny)
    {
        EgyeztetesDontes? dontes = kimenet switch
        {
            EgyeztetesKimenet.Javitva => new EgyeztetesDontes.Javitas([], 10144, "DWH203-10144", "c", new DateOnly(2026, 12, 12)),
            EgyeztetesKimenet.Blokkolt => new EgyeztetesDontes.Blokkolt(BlokkolasOka.NapiKorlatElerve),
            EgyeztetesKimenet.NincsTeendo => new EgyeztetesDontes.NincsTeendo(10144),
            _ => null,
        };
        _statusz.Eredmenyek.Add(Eredmeny(10145, StatuszLekerdezesKimenet.DwhHiba, HibasIdoIntervallum, HibanaploKimenet.Mentve) with
        {
            Egyeztetes = new EgyeztetesEredmeny(10145, "szallas", kimenet, null, dontes, "egyeztetés"),
        });

        await Vegrehajto().VegrehajtAsync(Feladat(FeladatForras.Utemezett), Ct);

        Assert.Equal(
            [(LogLevel.Error, StatuszEsemenyek.DwhHiba), (szint, esemeny)],
            _naplo.Bejegyzesek.Select(b => (b.Szint, b.Esemeny)));
    }

    private static VegrehajtandoFeladat Feladat(FeladatForras forras, int? adatkorId = null) =>
        new(9, new FeladatKeres(FeladatTipus.StatuszLekerdezes, forras, adatkorId), null);

    private static StatuszLekerdezesEredmeny Eredmeny(int id, StatuszLekerdezesKimenet kimenet, int uj, HibanaploKimenet naplo = HibanaploKimenet.NemKellett) =>
        new(id, "szallas", "DOC-" + id, kimenet, Feltoltve, uj, "ok", naplo);

    private StatuszLekerdezesVegrehajto Vegrehajto() => new(_statusz, _naploGyar.CreateLogger<StatuszLekerdezesVegrehajto>());

    private sealed class KamuStatusz : IStatuszLekerdezes
    {
        public List<StatuszLekerdezesEredmeny> Eredmenyek { get; } = [];

        public List<(int? AdatkorId, int FeladatId)> Hivasok { get; } = [];

        public StatuszLekerdezesEredmeny? Egy { get; set; }

        public List<(int KuldesLogId, int? AdatkorId, int FeladatId)> EgyHivasok { get; } = [];

        public Task<IReadOnlyList<StatuszLekerdezesEredmeny>> FuggoketAsync(int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken)
        {
            Hivasok.Add((adatkorId, kuldesFeladatId));
            return Task.FromResult<IReadOnlyList<StatuszLekerdezesEredmeny>>([.. Eredmenyek]);
        }

        public Task<StatuszLekerdezesEredmeny?> EgyetAsync(int kuldesLogId, int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken)
        {
            EgyHivasok.Add((kuldesLogId, adatkorId, kuldesFeladatId));
            return Task.FromResult(Egy);
        }

        public Task<StatuszLekerdezesEredmeny> LekerdezAsync(FeladatKuldes kuldes, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

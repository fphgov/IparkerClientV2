using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Time.Testing;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Egyeztetes;

/// <summary>
/// Az automatikus egyeztetés bekötése (FR-08, 6.9a, BR-58/3, BR-59, BR-59b, BR-59c): intervallum a hibanaplóból, napi
/// korlát az üzleti napra, végrehajtás a repón, <c>ERRORS</c> a nem javított esetekben. A checksumok szintetikusak.
/// </summary>
public sealed class AutomatikusEgyeztetesTests
{
    private const int FeladatId = 77;
    private const string Naplo203 =
        "iparker_szallas_735638_735638_20261210_20261212|203|Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)\n";

    // 2026-12-31 23:30 UTC = 2027-01-01 00:30 Budapest: az üzleti nap már 2027-01-01.
    private static readonly DateTimeOffset _most = new(2026, 12, 31, 23, 30, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");
    private static readonly int _szallas = AdatkorLeirok.Szallas.AdatkorId;

    private readonly FakeTimeProvider _ido = new(_most);
    private readonly KamuRepo _repo = new();
    private readonly KamuHibaNaplo _hibaNaplo = new();

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BR59c_regresszio_10144_sikeres_10145_elvetett_a_javitas_vegrehajtva_ERRORS_nelkul()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());

        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), HibasIdoIntervallum, Naplo203, FeladatId, Ct);

        Assert.NotNull(eredmeny);
        Assert.Equal((EgyeztetesKimenet.Javitva, 10145, "szallas"), (eredmeny.Kimenet, eredmeny.KuldesLogId, eredmeny.AdatkorKod));
        var javitas = Assert.Single(_repo.Vegrehajtott);
        Assert.Same(eredmeny.Dontes, javitas);
        Assert.Equal(
            [(10144, SikertelenFeltoltes, Sikeres), (10145, HibasIdoIntervallum, Elvetve)],
            javitas.Valtasok.Select(v => (v.KuldesLogId, v.RegiStatusz!.Value, v.UjStatusz)));
        Assert.All(javitas.Valtasok, v => Assert.Equal((ValtasForrasa.Egyeztetes, (int?)FeladatId), (v.Forras, v.KuldesFeladatId)));
        Assert.Equal(("DWH203-10144", new DateOnly(2026, 12, 12)), (javitas.UjUzenetAzonosito, javitas.KovetkezoTol));

        // BR-59: az esemény üzenetében a „DWH által igazolt” megjegyzés, az intervallum, a forrás és a DWH üzenete.
        Assert.Contains("DWH által igazolt [20261210 - 20261211], forrás: Hibauzenet203.", javitas.Valtasok[0].Uzenet, StringComparison.Ordinal);
        Assert.Contains("Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)", javitas.Valtasok[0].Uzenet, StringComparison.Ordinal);

        Assert.Contains("10144", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("2026-12-12", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
        Assert.Equal([(_szallas, new DateOnly(2027, 1, 1))], _repo.KorlatKerdesek);
    }

    [Fact]
    public async Task BR59b_a_napi_korlat_felett_a_lanc_blokkolt_es_ERRORS_jelzi()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        _repo.MaiSzam = EgyeztetesSzabaly.NapiKorlat;

        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), HibasIdoIntervallum, Naplo203, FeladatId, Ct);

        Assert.Equal((EgyeztetesKimenet.Blokkolt, (BlokkolasOka?)BlokkolasOka.NapiKorlatElerve), (eredmeny!.Kimenet, eredmeny.Ok));
        Assert.Empty(_repo.Vegrehajtott);
        var hiba = Assert.Single(_hibaNaplo.Bejegyzesek);
        Assert.Equal((AutomatikusEgyeztetes.HibaMsgData, (int?)10145), (hiba.Uzenet, hiba.KuldesLogId));
        Assert.Contains("NapiKorlatElerve", hiba.Kivetelek, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR59b_a_korlat_alatt_meg_javit()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        _repo.MaiSzam = EgyeztetesSzabaly.NapiKorlat - 1;

        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), HibasIdoIntervallum, Naplo203, FeladatId, Ct);

        Assert.Equal(EgyeztetesKimenet.Javitva, eredmeny!.Kimenet);
        Assert.Single(_repo.Vegrehajtott);
    }

    [Fact]
    public async Task BR59_a_kliens_is_igy_tudja_nincs_teendo_ERRORS_sorral()
    {
        _repo.Kuldesek.AddRange(
        [
            K(10144, 2026, 12, 10, 2026, 12, 11, Sikeres, "c10144"),
            K(10145, 2026, 12, 12, 2026, 12, 12, HibasIdoIntervallum, "c10145"),
        ]);

        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), HibasIdoIntervallum, Naplo203, FeladatId, Ct);

        Assert.Equal(EgyeztetesKimenet.NincsTeendo, eredmeny!.Kimenet);
        Assert.Empty(_repo.Vegrehajtott);
        Assert.Contains("más okból", Assert.Single(_hibaNaplo.Bejegyzesek).Kivetelek, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR59_a_DWH_elorebb_tart_a_lanc_blokkolt()
    {
        _repo.Kuldesek.AddRange([K(10143, 2026, 12, 8, 2026, 12, 9, Sikeres, "c10143")]);

        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), CsomagHibas, Naplo203, FeladatId, Ct);

        Assert.Equal((EgyeztetesKimenet.Blokkolt, (BlokkolasOka?)BlokkolasOka.DwhElorebbTart), (eredmeny!.Kimenet, eredmeny.Ok));
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR58_a_203_as_kuldes_hibanaplojaban_nincs_intervallum_ERRORS_jelzi()
    {
        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), HibasIdoIntervallum, "x|203|Hibas ido intervallum\n", FeladatId, Ct);

        Assert.Equal((EgyeztetesKimenet.NincsIntervallum, null, null), (eredmeny!.Kimenet, eredmeny.Intervallum, eredmeny.Dontes));
        Assert.Equal(10145, Assert.Single(_hibaNaplo.Bejegyzesek).KuldesLogId);
        Assert.Empty(_repo.KorlatKerdesek);
    }

    [Fact]
    public async Task BR58_a_210_es_kuldes_203_as_sor_nelkul_nem_egyeztet()
    {
        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), CsomagHibas, "x|20|hibás oszlopszám\n", FeladatId, Ct);

        Assert.Null(eredmeny);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
        Assert.Empty(_repo.KorlatKerdesek);
    }

    [Theory]
    [InlineData(22)]
    [InlineData(Sikeres)]
    [InlineData(Ismeretlen)]
    public async Task FR08_csak_a_203_es_a_210_indit_egyeztetest(int statusz)
    {
        var eredmeny = await Egyeztetes().HibanaplobolAsync(Elutasitott(), statusz, Naplo203, FeladatId, Ct);

        Assert.Null(eredmeny);
        Assert.Empty(_repo.KorlatKerdesek);
    }

    [Fact]
    public async Task BR52_ha_a_vegrehajtas_utkozik_a_kivetel_tovabbmegy()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        _repo.Utkozes = true;

        await Assert.ThrowsAsync<AllapotUtkozesException>(() =>
            Egyeztetes().HibanaplobolAsync(Elutasitott(), HibasIdoIntervallum, Naplo203, FeladatId, Ct));
    }

    [Fact]
    public void Null_bemenetre_kivetel()
    {
        var szabaly = new EgyeztetesSzabaly(new AllapotGep(_ido));
        Assert.Throws<ArgumentNullException>(() => new AutomatikusEgyeztetes(null!, szabaly, _hibaNaplo, _ido, _zona));
        Assert.Throws<ArgumentNullException>(() => new AutomatikusEgyeztetes(_repo, null!, _hibaNaplo, _ido, _zona));
        Assert.Throws<ArgumentNullException>(() => new AutomatikusEgyeztetes(_repo, szabaly, null!, _ido, _zona));
        Assert.Throws<ArgumentNullException>(() => new AutomatikusEgyeztetes(_repo, szabaly, _hibaNaplo, null!, _zona));
        Assert.Throws<ArgumentNullException>(() => new AutomatikusEgyeztetes(_repo, szabaly, _hibaNaplo, _ido, null!));
    }

    // A 10145 a státuszlekérdezés előtt feltöltött volt; az egyeztetés a repóból olvassa a mostani állapotot (203).
    private static FeladatKuldes Elutasitott() =>
        new(10145, _szallas, new KuldesiIdoszak(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 12)), Feltoltve, "DOC-10145");

    private static KuldesAllapot[] RegresszioKiindulas() =>
    [
        K(10143, 2026, 12, 8, 2026, 12, 9, Sikeres, "c10143", "DOC-10143"),
        K(10144, 2026, 12, 10, 2026, 12, 11, SikertelenFeltoltes, "c10144"),
        K(10145, 2026, 12, 10, 2026, 12, 12, HibasIdoIntervallum, "c10145", "DOC-10145"),
    ];

    private static KuldesAllapot K(int id, int ev1, int ho1, int nap1, int ev2, int ho2, int nap2, int statusz, string? checksum, string? uzenetAzonosito = null) =>
        new(id, new KuldesiIdoszak(new DateOnly(ev1, ho1, nap1), new DateOnly(ev2, ho2, nap2)), statusz, checksum, uzenetAzonosito);

    private AutomatikusEgyeztetes Egyeztetes() =>
        new(_repo, new EgyeztetesSzabaly(new AllapotGep(_ido)), _hibaNaplo, _ido, _zona);

    private sealed class KamuRepo : IEgyeztetesRepository
    {
        public List<KuldesAllapot> Kuldesek { get; } = [];

        public int MaiSzam { get; set; }

        public bool Utkozes { get; set; }

        public List<(int AdatkorId, DateOnly Nap)> KorlatKerdesek { get; } = [];

        public List<EgyeztetesDontes.Javitas> Vegrehajtott { get; } = [];

        public Task<IReadOnlyList<KuldesAllapot>> EgyeztetesKuldesekAsync(int adatkorId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KuldesAllapot>>(Kuldesek);

        public Task<int> MaiEgyeztetesekSzamaAsync(int adatkorId, DateOnly nap, CancellationToken cancellationToken)
        {
            KorlatKerdesek.Add((adatkorId, nap));
            return Task.FromResult(MaiSzam);
        }

        public Task EgyeztetestVegrehajtAsync(EgyeztetesDontes.Javitas javitas, CancellationToken cancellationToken)
        {
            if (Utkozes)
            {
                throw new AllapotUtkozesException(javitas.IgazoltKuldesLogId, SikertelenFeltoltes);
            }

            Vegrehajtott.Add(javitas);
            return Task.CompletedTask;
        }
    }

    private sealed class KamuHibaNaplo : IHibaNaplo
    {
        public List<HibaBejegyzes> Bejegyzesek { get; } = [];

        public Task RogzitAsync(HibaBejegyzes bejegyzes, CancellationToken cancellationToken)
        {
            Bejegyzesek.Add(bejegyzes);
            return Task.CompletedTask;
        }
    }
}

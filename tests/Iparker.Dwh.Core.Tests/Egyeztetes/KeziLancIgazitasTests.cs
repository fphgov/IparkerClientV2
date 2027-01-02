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
/// A kézi lánc-igazítás (FR-21, BR-59d, pontosítás 0.29): az előnézet nem ír, az ujjlenyomat a <c>KuldesLog</c>
/// változását jelzi, a végrehajtás csak érvényes, friss előnézetre fut, és <c>ERRORS</c> sort ír. A checksumok
/// szintetikusak.
/// </summary>
public sealed class KeziLancIgazitasTests
{
    private const int ElonezetId = 500;
    private const int VegrehajtasId = 501;
    private const string Indoklas = "DWH support közölte: a 10144 megérkezett.";

    private static readonly int _szallas = AdatkorLeirok.Szallas.AdatkorId;
    private static readonly int _uzlet = AdatkorLeirok.Uzlet.AdatkorId;
    private static readonly DateOnly _tol = new(2026, 12, 10);
    private static readonly DateOnly _ig = new(2026, 12, 11);

    private readonly FakeTimeProvider _ido = new(new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero));
    private readonly KamuRepo _repo = new();
    private readonly KamuFeladatok _feladatok = new();
    private readonly KamuHibaNaplo _hibaNaplo = new();

    public static TheoryData<string> Valtozasok => ["uj_kuldes", "allapot", "uzenetAzonosito", "checksum", "idoszak"];

    public static TheoryData<string, string> ErvenytelenElonezetek => new()
    {
        { "hianyzik", "nem található" },
        { "mas_tipus", "nem lánc-igazítás előnézete" },
        { "vegrehajtas", "nem lánc-igazítás előnézete" },
        { "hibas_json", "nem lánc-igazítás előnézete" },
        { "hibas", "nem kész (állapota Hibas)" },
        { "fut", "nem kész (állapota Fut)" },
        { "mas_adatkor", "más adatkörre szól" },
        { "mas_tol", "időszaka vagy forrása eltér" },
        { "mas_ig", "időszaka vagy forrása eltér" },
        { "mas_forras", "időszaka vagy forrása eltér" },
        { "nincs_ujjlenyomat", "nincs ujjlenyomat" },
    };

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BR59d_az_elonezet_javaslatot_es_ujjlenyomatot_ad_es_semmit_nem_ir()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(ElonezetId), Ct);

        Assert.Equal((LancIgazitasKimenet.Elonezet, (int?)10144), (eredmeny.Kimenet, eredmeny.IgazoltKuldesLogId));
        Assert.Contains("10144 (60 → 50), UzenetAzonosito: (üres) → KEZI-10144-DWH203", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("Elvetve: 10145 (203 → 902).", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("(c10144, BR-59a)", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("2026-12-12-tól", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Equal(KuldesLogUjjlenyomat.Szamol(RegresszioKiindulas()), KuldesLogUjjlenyomat.Kiolvas(eredmeny.Uzenet));

        // Az előnézet nem módosít semmit, ERRORS sort sem ír (BR-59d, 0.29).
        Assert.Empty(_repo.Vegrehajtott);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
        Assert.Empty(_feladatok.Kerdezett);
        Assert.True(eredmeny.Lezaras().Sikeres);
    }

    [Fact]
    public async Task BR59d_nem_javithato_elonezet_Hibas_az_okkal_es_nem_ir()
    {
        // A kliens utolsó sikeres küldése a DWH szerinti B után ér véget.
        _repo.Kuldesek.AddRange([.. RegresszioKiindulas(), K(10146, 2026, 12, 12, 2026, 12, 13, Sikeres, "c10146", "DOC-10146")]);

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(ElonezetId), Ct);

        Assert.Equal((LancIgazitasKimenet.NemJavithato, (BlokkolasOka?)BlokkolasOka.KliensElorebbTart), (eredmeny.Kimenet, eredmeny.Ok));
        Assert.Null(KuldesLogUjjlenyomat.Kiolvas(eredmeny.Uzenet));
        Assert.False(eredmeny.Lezaras().Sikeres);
        Assert.Empty(_repo.Vegrehajtott);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR59d_nincs_teendo_elonezet_Hibas()
    {
        _repo.Kuldesek.Add(K(10144, 2026, 12, 10, 2026, 12, 11, Sikeres, "c10144", "DOC-10144"));

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(ElonezetId), Ct);

        Assert.Equal((LancIgazitasKimenet.NemJavithato, (BlokkolasOka?)null), (eredmeny.Kimenet, eredmeny.Ok));
        Assert.Contains("nincs teendő", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.False(eredmeny.Lezaras().Sikeres);
    }

    [Fact]
    public async Task BR59c_BR59d_a_jovahagyott_elonezet_vegrehajtasa_a_kezi_javitas_vegeredmenyet_adja_ERRORS_sorral()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        await ElonezetetMentAsync();

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId, ElonezetId), Ct);

        Assert.Equal((LancIgazitasKimenet.Vegrehajtva, (int?)10144, (int?)ElonezetId), (eredmeny.Kimenet, eredmeny.IgazoltKuldesLogId, eredmeny.ElonezetFeladatId));
        var javitas = Assert.Single(_repo.Vegrehajtott);
        Assert.Equal(
            [(10144, SikertelenFeltoltes, Sikeres), (10145, HibasIdoIntervallum, Elvetve)],
            javitas.Valtasok.Select(v => (v.KuldesLogId, v.RegiStatusz!.Value, v.UjStatusz)));
        Assert.All(javitas.Valtasok, v => Assert.Equal((ValtasForrasa.LancIgazitas, (int?)VegrehajtasId), (v.Forras, v.KuldesFeladatId)));
        Assert.Equal(("KEZI-10144-DWH203", "c10144", new DateOnly(2026, 12, 12)), (javitas.UjUzenetAzonosito, javitas.ElozoChecksum, javitas.KovetkezoTol));

        // Visszakövethetőség (BR-59d): az indoklás az eseményekben és az ERRORS-ban, az UzenetAzonosito régi és új értéke.
        Assert.Contains("UzenetAzonosito: (üres) → KEZI-10144-DWH203. Indoklás: " + Indoklas, javitas.Valtasok[0].Uzenet, StringComparison.Ordinal);
        Assert.EndsWith("Indoklás: " + Indoklas, javitas.Valtasok[1].Uzenet, StringComparison.Ordinal);
        var hiba = Assert.Single(_hibaNaplo.Bejegyzesek);
        Assert.Equal((KeziLancIgazitas.HibaMsgData, (int?)10144), (hiba.Uzenet, hiba.KuldesLogId));
        Assert.Contains("Indoklás: " + Indoklas, hiba.Kivetelek, StringComparison.Ordinal);
        Assert.Contains("elvetve (902): 10145", hiba.Kivetelek, StringComparison.Ordinal);
        Assert.Equal([ElonezetId], _feladatok.Kerdezett);
        Assert.True(eredmeny.Lezaras().Sikeres);
        Assert.Equal(10144, eredmeny.Lezaras().KuldesLogId);
    }

    [Theory]
    [MemberData(nameof(Valtozasok))]
    public async Task BR59d_ha_a_KuldesLog_az_elonezet_ota_valtozott_a_vegrehajtas_leall(string valtozas)
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        await ElonezetetMentAsync();
        var k = _repo.Kuldesek;
        switch (valtozas)
        {
            case "uj_kuldes":
                k.Add(K(10147, 2026, 12, 12, 2026, 12, 16, Bizonytalan, "c10147"));
                break;
            case "allapot":
                k[2] = k[2] with { FolyamatStatuszId = CsomagHibas };
                break;
            case "uzenetAzonosito":
                k[1] = k[1] with { UzenetAzonosito = "DOC-10144" };
                break;
            case "checksum":
                k[1] = k[1] with { Checksum = "masik" };
                break;
            default:
                k[2] = k[2] with { Idoszak = new KuldesiIdoszak(_tol, new DateOnly(2026, 12, 13)) };
                break;
        }

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId, ElonezetId), Ct);

        Assert.Equal(LancIgazitasKimenet.ElavultElonezet, eredmeny.Kimenet);
        Assert.Contains("új előnézet kell", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.False(eredmeny.Lezaras().Sikeres);
        Assert.Empty(_repo.Vegrehajtott);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR59d_egy_elonezet_csak_egyszer_hajthato_vegre()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        _repo.VegrehajtaskorAlkalmaz = true;
        await ElonezetetMentAsync();

        var elso = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId, ElonezetId), Ct);
        var masodik = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId + 1, ElonezetId), Ct);

        Assert.Equal((LancIgazitasKimenet.Vegrehajtva, LancIgazitasKimenet.ElavultElonezet), (elso.Kimenet, masodik.Kimenet));
        Assert.Single(_repo.Vegrehajtott);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR52_BR59d_ha_a_vegrehajtas_utkozik_elavult_elonezet_ERRORS_nelkul()
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        await ElonezetetMentAsync();
        _repo.Utkozes = true;

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId, ElonezetId), Ct);

        Assert.Equal(LancIgazitasKimenet.ElavultElonezet, eredmeny.Kimenet);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Theory]
    [MemberData(nameof(ErvenytelenElonezetek))]
    public async Task BR59d_ervenytelen_elonezetre_a_vegrehajtas_elutasitva_semmi_nem_valtozik(string eset, string vartSzoveg)
    {
        _repo.Kuldesek.AddRange(RegresszioKiindulas());
        await ElonezetetMentAsync();
        var jo = _feladatok.Sorok[ElonezetId];
        switch (eset)
        {
            case "hianyzik":
                _feladatok.Sorok.Remove(ElonezetId);
                break;
            case "mas_tipus":
                _feladatok.Sorok[ElonezetId] = jo with { Tipus = nameof(FeladatTipus.DryRun) };
                break;
            case "vegrehajtas":
                _feladatok.Sorok[ElonezetId] = jo with { Parameterek = """{"Tol":"2026-12-10","Ig":"2026-12-11","DwhForras":"SupportKozles","ElonezetFeladatId":1}""" };
                break;
            case "hibas_json":
                _feladatok.Sorok[ElonezetId] = jo with { Parameterek = "{nem json" };
                break;
            case "hibas":
                _feladatok.Sorok[ElonezetId] = jo with { Allapot = FeladatAllapot.Hibas };
                break;
            case "fut":
                _feladatok.Sorok[ElonezetId] = jo with { Allapot = FeladatAllapot.Fut };
                break;
            case "mas_adatkor":
                _feladatok.Sorok[ElonezetId] = jo with { AdatkorId = _uzlet };
                break;
            case "mas_tol":
                _feladatok.Sorok[ElonezetId] = jo with { Parameterek = """{"Tol":"2026-12-09","Ig":"2026-12-11","DwhForras":"SupportKozles"}""" };
                break;
            case "mas_ig":
                _feladatok.Sorok[ElonezetId] = jo with { Parameterek = """{"Tol":"2026-12-10","Ig":"2026-12-12","DwhForras":"SupportKozles"}""" };
                break;
            case "mas_forras":
                _feladatok.Sorok[ElonezetId] = jo with { Parameterek = """{"Tol":"2026-12-10","Ig":"2026-12-11","DwhForras":"Hibauzenet203"}""" };
                break;
            default:
                _feladatok.Sorok[ElonezetId] = jo with { EredmenyUzenet = "Lánc-igazítás előnézete." };
                break;
        }

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId, ElonezetId), Ct);

        Assert.Equal(LancIgazitasKimenet.ErvenytelenElonezet, eredmeny.Kimenet);
        Assert.Contains(vartSzoveg, eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.False(eredmeny.Lezaras().Sikeres);
        Assert.Empty(_repo.Vegrehajtott);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR59d_a_vegrehajtas_checksum_nelkuli_igazolt_kuldesnel_is_blokkol()
    {
        // Az ujjlenyomat egyezik, de a döntés nem javítás: a végrehajtás elutasítva (nem fordulhat elő kész előnézettel).
        _repo.Kuldesek.AddRange([RegresszioKiindulas()[0], K(10144, 2026, 12, 10, 2026, 12, 11, SikertelenFeltoltes, null)]);
        _feladatok.Sorok[ElonezetId] = new TaroltFeladat(
            ElonezetId,
            nameof(FeladatTipus.LancIgazitas),
            _szallas,
            """{"Tol":"2026-12-10","Ig":"2026-12-11","DwhForras":"SupportKozles"}""",
            FeladatAllapot.Kesz,
            KuldesLogUjjlenyomat.Elotag + KuldesLogUjjlenyomat.Szamol(_repo.Kuldesek));

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(VegrehajtasId, ElonezetId), Ct);

        Assert.Equal(LancIgazitasKimenet.ErvenytelenElonezet, eredmeny.Kimenet);
        Assert.Contains(nameof(BlokkolasOka.HianyzoChecksum), eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Empty(_repo.Vegrehajtott);
    }

    [Fact]
    public async Task BR59d_meglevo_UzenetAzonositonal_az_esemeny_a_megmaradt_erteket_jelzi()
    {
        _repo.Kuldesek.AddRange([RegresszioKiindulas()[0], K(10144, 2026, 12, 10, 2026, 12, 11, Bizonytalan, "c10144", "DOC-10144")]);

        var eredmeny = await Igazitas().VegrehajtAsync(Feladat(ElonezetId), Ct);

        Assert.Contains("UzenetAzonosito: DOC-10144 (marad).", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("Elvetve: nincs.", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR59d_az_indoklas_csak_kezi_modban_kerul_az_esemenybe()
    {
        var szabaly = new EgyeztetesSzabaly(new AllapotGep(_ido));
        var dwh = new DwhIntervallum(new KuldesiIdoszak(_tol, _ig), IntervallumForrasa.Hibauzenet203, null);

        var auto = Assert.IsType<EgyeztetesDontes.Javitas>(szabaly.Dont(RegresszioKiindulas(), dwh, ValtasForrasa.Egyeztetes, 0, null, Indoklas));
        var kezi = Assert.IsType<EgyeztetesDontes.Javitas>(szabaly.Dont(RegresszioKiindulas(), dwh, ValtasForrasa.LancIgazitas, 0, null, "  "));

        Assert.All(auto.Valtasok, v => Assert.DoesNotContain("Indoklás", v.Uzenet, StringComparison.Ordinal));
        Assert.All(auto.Valtasok, v => Assert.DoesNotContain("UzenetAzonosito", v.Uzenet, StringComparison.Ordinal));
        Assert.EndsWith("UzenetAzonosito: (üres) → KEZI-10144-DWH203.", kezi.Valtasok[0].Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("Indoklás", kezi.Valtasok[1].Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR59d_az_ujjlenyomat_sorrendfuggetlen_es_minden_mezore_erzekeny()
    {
        var alap = RegresszioKiindulas();
        var h = KuldesLogUjjlenyomat.Szamol(alap);

        Assert.Equal(h, KuldesLogUjjlenyomat.Szamol(alap.Reverse()));
        Assert.Matches("^[0-9a-f]{64}$", h);
        Assert.NotEqual(h, KuldesLogUjjlenyomat.Szamol(alap[..2]));
        Assert.NotEqual(h, KuldesLogUjjlenyomat.Szamol([alap[0], alap[1], alap[2] with { KuldesLogId = 10146 }]));
        Assert.NotEqual(h, KuldesLogUjjlenyomat.Szamol([alap[0], alap[1] with { Checksum = null }, alap[2]]));
        Assert.NotEqual(h, KuldesLogUjjlenyomat.Szamol([alap[0], alap[1] with { UzenetAzonosito = "DOC-10144" }, alap[2]]));
        Assert.NotEqual(h, KuldesLogUjjlenyomat.Szamol([alap[0], alap[1] with { FolyamatStatuszId = Bizonytalan }, alap[2]]));
        Assert.NotEqual(h, KuldesLogUjjlenyomat.Szamol([alap[0], alap[1] with { Idoszak = new KuldesiIdoszak(_tol, _tol) }, alap[2]]));
        Assert.NotEqual(KuldesLogUjjlenyomat.Szamol([]), h);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("nincs benne", null)]
    [InlineData("Ujjlenyomat: ", null)]
    [InlineData("a\r\nUjjlenyomat: abc\r\n", "abc")]
    [InlineData("Ujjlenyomat: régi\nUjjlenyomat: új", "új")]
    public void BR59d_az_ujjlenyomat_kiolvasasa(string? szoveg, string? vart) =>
        Assert.Equal(vart, KuldesLogUjjlenyomat.Kiolvas(szoveg));

    [Fact]
    public async Task A_nem_lanc_igazitas_feladat_programhiba()
    {
        var feladat = new VegrehajtandoFeladat(1, new FeladatKeres(FeladatTipus.DryRun, FeladatForras.Kezi, _szallas), null);

        await Assert.ThrowsAsync<ArgumentException>(() => Igazitas().VegrehajtAsync(feladat, Ct));
    }

    // A 2026-12-18-i állapot (BR-59c): a 10145 státuszlekérdezése után, szintetikus checksumokkal.
    private static KuldesAllapot[] RegresszioKiindulas() =>
    [
        K(10143, 2026, 12, 8, 2026, 12, 9, Sikeres, "c10143", "DOC-10143"),
        K(10144, 2026, 12, 10, 2026, 12, 11, SikertelenFeltoltes, "c10144"),
        K(10145, 2026, 12, 10, 2026, 12, 12, HibasIdoIntervallum, "c10145", "DOC-10145"),
    ];

    private static KuldesAllapot K(int id, int ev1, int ho1, int nap1, int ev2, int ho2, int nap2, int statusz, string? checksum, string? uzenetAzonosito = null) =>
        new(id, new KuldesiIdoszak(new DateOnly(ev1, ho1, nap1), new DateOnly(ev2, ho2, nap2)), statusz, checksum, uzenetAzonosito);

    private static VegrehajtandoFeladat Feladat(int id, int? elonezetId = null) => new(
        id,
        new FeladatKeres(FeladatTipus.LancIgazitas, FeladatForras.Kezi, _szallas, Indoklas, null, _tol, _ig, IntervallumForrasa.SupportKozles, elonezetId),
        new KuldesiIdoszak(_tol, _ig));

    private KeziLancIgazitas Igazitas() => new(_repo, _feladatok, new EgyeztetesSzabaly(new AllapotGep(_ido)), _hibaNaplo);

    // Lefuttatja az előnézetet, és a feldolgozó módjára elmenti a feladatot.
    private async Task ElonezetetMentAsync()
    {
        var elonezet = await Igazitas().VegrehajtAsync(Feladat(ElonezetId), Ct);
        Assert.Equal(LancIgazitasKimenet.Elonezet, elonezet.Kimenet);
        _feladatok.Sorok[ElonezetId] = new TaroltFeladat(
            ElonezetId,
            nameof(FeladatTipus.LancIgazitas),
            _szallas,
            """{"Tol":"2026-12-10","Ig":"2026-12-11","DwhForras":"SupportKozles"}""",
            elonezet.Lezaras().Allapot,
            elonezet.Lezaras().Uzenet);
    }

    private sealed class KamuRepo : IEgyeztetesRepository
    {
        public List<KuldesAllapot> Kuldesek { get; } = [];

        public bool Utkozes { get; set; }

        public bool VegrehajtaskorAlkalmaz { get; set; }

        public List<EgyeztetesDontes.Javitas> Vegrehajtott { get; } = [];

        public Task<IReadOnlyList<KuldesAllapot>> EgyeztetesKuldesekAsync(int adatkorId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KuldesAllapot>>([.. Kuldesek]);

        public Task<int> MaiEgyeztetesekSzamaAsync(int adatkorId, DateOnly nap, CancellationToken cancellationToken) =>
            throw new NotSupportedException("A lánc-igazítás nem számol napi korlátot (BR-59b).");

        public Task EgyeztetestVegrehajtAsync(EgyeztetesDontes.Javitas javitas, CancellationToken cancellationToken)
        {
            if (Utkozes)
            {
                throw new AllapotUtkozesException(javitas.IgazoltKuldesLogId, SikertelenFeltoltes);
            }

            Vegrehajtott.Add(javitas);
            if (VegrehajtaskorAlkalmaz)
            {
                foreach (var v in javitas.Valtasok)
                {
                    var i = Kuldesek.FindIndex(k => k.KuldesLogId == v.KuldesLogId);
                    Kuldesek[i] = Kuldesek[i] with
                    {
                        FolyamatStatuszId = v.UjStatusz,
                        UzenetAzonosito = v.KuldesLogId == javitas.IgazoltKuldesLogId ? javitas.UjUzenetAzonosito ?? Kuldesek[i].UzenetAzonosito : Kuldesek[i].UzenetAzonosito,
                    };
                }
            }

            return Task.CompletedTask;
        }
    }

    private sealed class KamuFeladatok : IKuldesFeladatRepository
    {
        public Dictionary<int, TaroltFeladat> Sorok { get; } = [];

        public List<int> Kerdezett { get; } = [];

        public Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken)
        {
            Kerdezett.Add(kuldesFeladatId);
            return Task.FromResult(Sorok.GetValueOrDefault(kuldesFeladatId));
        }

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken) => throw new NotSupportedException();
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

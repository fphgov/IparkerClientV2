using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Tests.Idoszak;
using Iparker.Dwh.Core.Zarolas;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Feladat;

/// <summary>
/// A feladatfeldolgozó egy köre (SPEC 9.4/2, 0.21; FR-19, FR-20, BR-70): zár előbb, kivétel, újravalidálás, végrehajtás,
/// lezárás; a végrehajtás hibája a feladatot zárja le, nem a feldolgozót.
/// </summary>
public sealed class FeladatFeldolgozasTests
{
    private const string Peldany = "TESZTGEP 1.0";
    private const int Szallas = 3;

    // 2027-01-01 10:00 UTC = 11:00 Budapest: a tegnap 2026-12-31.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly KamuZar _zar = new();
    private readonly KamuFeladatok _feladatok;
    private readonly KamuKuldesek _kuldesek = new();
    private readonly List<IFeladatVegrehajto> _vegrehajtok = [];

    public FeladatFeldolgozasTests()
    {
        _feladatok = new KamuFeladatok(_zar);

        // Szállás: az utolsó sikeres küldés 2026-12-30-ig; a pótlás időszaka 2026-12-31.
        _kuldesek.Kuldesek.Add(new FeladatKuldes(100, Szallas, new KuldesiIdoszak(new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 30)), Sikeres));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public async Task FR20_foglalt_zarnal_nem_vesz_ki_feladatot_es_nem_var()
    {
        _zar.Foglalt = true;
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct);

        Assert.Same(FeldolgozasEredmeny.ZarFoglalt, eredmeny);
        Assert.Equal(TimeSpan.Zero, _zar.KertVarakozas);
        Assert.Single(_feladatok.Sor);
        Assert.Empty(_feladatok.Lezarasok);
    }

    [Fact]
    public async Task SPEC942_nincs_varakozo_feladat_a_zar_elengedve()
    {
        var eredmeny = await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct);

        Assert.Same(FeldolgozasEredmeny.NincsFeladat, eredmeny);
        Assert.Equal(Peldany, _feladatok.KertPeldany);
        Assert.True(_feladatok.ZarAlattKivett);
        Assert.True(_zar.Elengedve);
    }

    [Fact]
    public async Task SPEC942_ervenyes_feladat_a_vegrehajto_a_validacio_idoszakaval_fut_es_Kesz()
    {
        VegrehajtoKesz(FeladatTipus.PotloKuldes, kuldesLogId: 555);
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.Vegrehajtva, eredmeny.Kimenet);
        var vegrehajtott = Assert.Single(((KamuVegrehajto)_vegrehajtok[0]).Hivasok);
        Assert.Equal(7, vegrehajtott.KuldesFeladatId);
        Assert.Equal(new KuldesiIdoszak(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31)), vegrehajtott.Idoszak);
        Assert.Equal(Szallas, _kuldesek.KertAdatkor);

        var (id, lezaras, zarAlatt) = Assert.Single(_feladatok.Lezarasok);
        Assert.Equal(7, id);
        Assert.Equal(FeladatLezaras.Kesz("kész", 555), lezaras);
        Assert.True(zarAlatt);
        Assert.True(eredmeny.Lezarva);
        Assert.True(_zar.Elengedve);
    }

    [Fact]
    public async Task SPEC942_a_vegrehajto_hibas_eredmenye_Hibas_lezaras()
    {
        _vegrehajtok.Add(new KamuVegrehajto(FeladatTipus.PotloKuldes, _ => Task.FromResult(FeladatLezaras.Hibas("DWH-hiba", 556))));
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.Vegrehajtva, eredmeny.Kimenet);
        Assert.Equal(FeladatLezaras.Hibas("DWH-hiba", 556), Assert.Single(_feladatok.Lezarasok).Lezaras);
    }

    [Fact]
    public async Task FR19_ujravalidalaskor_ervenytelen_feladat_Hibas_az_okokkal_vegrehajtas_nelkul()
    {
        // Közben elment a pótlás: a lánc naprakész.
        _kuldesek.Kuldesek.Add(new FeladatKuldes(101, Szallas, new KuldesiIdoszak(new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31)), Sikeres));
        VegrehajtoKesz(FeladatTipus.PotloKuldes);
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.Ervenytelen, eredmeny.Kimenet);
        Assert.Equal([FeladatHibaOka.LancNaprakesz], eredmeny.ElutasitasOkai);
        Assert.Empty(((KamuVegrehajto)_vegrehajtok[0]).Hivasok);
        var lezaras = Assert.Single(_feladatok.Lezarasok).Lezaras;
        Assert.Equal(FeladatAllapot.Hibas, lezaras.Allapot);
        Assert.Equal("A feladat a végrehajtás előtti ellenőrzéskor érvénytelen (FR-19): LancNaprakesz.", lezaras.Uzenet);
    }

    [Fact]
    public async Task FR19_hibas_Parameterek_HibasParameterek_okkal()
    {
        VegrehajtoKesz(FeladatTipus.DryRun);
        _feladatok.Sor.Enqueue(new KivettFeladat(8, "DryRun", "Kezi", Szallas, """{"Tol":"2026/12/01"}""", null, default));

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.Ervenytelen, eredmeny.Kimenet);
        Assert.Equal([FeladatHibaOka.HibasParameterek], eredmeny.ElutasitasOkai);
        Assert.Null(_kuldesek.KertAdatkor);
        Assert.Equal(FeladatAllapot.Hibas, Assert.Single(_feladatok.Lezarasok).Lezaras.Allapot);
    }

    [Fact]
    public async Task SPEC942_vegrehajto_nelkuli_tipus_Hibas()
    {
        _feladatok.Sor.Enqueue(new KivettFeladat(9, "Kapcsolatteszt", "Kezi", null, null, null, default));

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.NincsVegrehajto, eredmeny.Kimenet);
        Assert.Equal(
            FeladatLezaras.Hibas("A(z) Kapcsolatteszt feladattípust ez a worker-verzió még nem hajtja végre."),
            Assert.Single(_feladatok.Lezarasok).Lezaras);
    }

    [Fact]
    public async Task SPEC942_a_vegrehajto_kivetele_Hibas_lezaras_csak_a_kivetel_tipusaval()
    {
        _vegrehajtok.Add(new KamuVegrehajto(FeladatTipus.PotloKuldes, _ => throw new InvalidOperationException("Kiss Anna sora hibás")));
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.Kivetel, eredmeny.Kimenet);
        Assert.IsType<InvalidOperationException>(eredmeny.Kivetel);
        var lezaras = Assert.Single(_feladatok.Lezarasok).Lezaras;
        Assert.Equal(FeladatAllapot.Hibas, lezaras.Allapot);
        Assert.Contains(nameof(InvalidOperationException), lezaras.Uzenet, StringComparison.Ordinal);

        // NFR-30: a kivétel üzenete (benne akár személyes adat) nem kerül az eredményüzenetbe.
        Assert.DoesNotContain("Kiss Anna", lezaras.Uzenet, StringComparison.Ordinal);
        Assert.True(_zar.Elengedve);
    }

    [Fact]
    public async Task SPEC942_az_ujravalidalas_adatbazis_hibaja_is_a_feladatot_zarja_le()
    {
        _kuldesek.Hiba = new TimeoutException();
        VegrehajtoKesz(FeladatTipus.PotloKuldes);
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.Equal(FeladatKimenet.Kivetel, eredmeny.Kimenet);
        Assert.Equal(FeladatAllapot.Hibas, Assert.Single(_feladatok.Lezarasok).Lezaras.Allapot);
    }

    [Fact]
    public async Task SPEC942_leallitaskor_a_feladat_Hibas_a_lezaras_nem_szakad_meg()
    {
        using var leallitas = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        _vegrehajtok.Add(new KamuVegrehajto(FeladatTipus.PotloKuldes, async ct =>
        {
            await leallitas.CancelAsync();
            ct.ThrowIfCancellationRequested();
            return FeladatLezaras.Kesz("nem jut ide");
        }));
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, leallitas.Token));

        Assert.Equal(FeladatKimenet.Megszakitva, eredmeny.Kimenet);
        Assert.Equal(FeladatLezaras.Hibas(FeladatFeldolgozas.LeallitasUzenet), Assert.Single(_feladatok.Lezarasok).Lezaras);
        Assert.False(_feladatok.LezarasTokenMegszakitva);
    }

    [Fact]
    public async Task SPEC942_ha_a_feladat_kozben_mar_nem_futott_a_lezaras_nem_irodik_ki()
    {
        _feladatok.LezarEredmeny = false;
        VegrehajtoKesz(FeladatTipus.PotloKuldes);
        _feladatok.Sor.Enqueue(Potlo());

        var eredmeny = Assert.IsType<FeldolgozasEredmeny.Feldolgozva>(await Feldolgozo().EgyetFeldolgozAsync(Peldany, Ct));

        Assert.False(eredmeny.Lezarva);
    }

    [Fact]
    public void Tipusonkent_legfeljebb_egy_vegrehajto()
    {
        VegrehajtoKesz(FeladatTipus.PotloKuldes);
        VegrehajtoKesz(FeladatTipus.PotloKuldes);

        Assert.Throws<ArgumentException>(Feldolgozo);
    }

    [Fact]
    public void Konstruktor_null_ellenorzes()
    {
        var ido = new RogzitettIdo(_most);
        var zona = Budapest;
        Assert.Throws<ArgumentNullException>(() => new FeladatFeldolgozas(null!, _feladatok, _kuldesek, [], ido, zona));
        Assert.Throws<ArgumentNullException>(() => new FeladatFeldolgozas(_zar, null!, _kuldesek, [], ido, zona));
        Assert.Throws<ArgumentNullException>(() => new FeladatFeldolgozas(_zar, _feladatok, null!, [], ido, zona));
        Assert.Throws<ArgumentNullException>(() => new FeladatFeldolgozas(_zar, _feladatok, _kuldesek, null!, ido, zona));
        Assert.Throws<ArgumentNullException>(() => new FeladatFeldolgozas(_zar, _feladatok, _kuldesek, [], null!, zona));
        Assert.Throws<ArgumentNullException>(() => new FeladatFeldolgozas(_zar, _feladatok, _kuldesek, [], ido, null!));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(" ")]
    public async Task A_worker_peldany_kotelezo(string? peldany)
    {
        await Assert.ThrowsAnyAsync<ArgumentException>(() => Feldolgozo().EgyetFeldolgozAsync(peldany!, Ct));
    }

    [Fact]
    public void Az_elutasitas_uzenete_az_okok_nevevel()
    {
        Assert.Equal(
            "A feladat a végrehajtás előtti ellenőrzéskor érvénytelen (FR-19): FolyamatbanLevoKuldes, BizonytalanKuldes.",
            FeladatFeldolgozas.ElutasitasUzenet([FeladatHibaOka.FolyamatbanLevoKuldes, FeladatHibaOka.BizonytalanKuldes]));
    }

    [Fact]
    public void A_lezaras_sikeressege_az_allapotbol()
    {
        Assert.True(FeladatLezaras.Kesz("x").Sikeres);
        Assert.False(FeladatLezaras.Hibas("x").Sikeres);
    }

    private static KivettFeladat Potlo() => new(7, "PotloKuldes", "Kezi", Szallas, null, null, default);

    private void VegrehajtoKesz(FeladatTipus tipus, int? kuldesLogId = null) =>
        _vegrehajtok.Add(new KamuVegrehajto(tipus, _ => Task.FromResult(FeladatLezaras.Kesz("kész", kuldesLogId))));

    private FeladatFeldolgozas Feldolgozo() => new(_zar, _feladatok, _kuldesek, _vegrehajtok, new RogzitettIdo(_most), Budapest);

    private sealed class KamuZar : IKuldesiZar
    {
        public bool Foglalt { get; set; }

        public bool Fogva { get; private set; }

        public bool Elengedve { get; private set; }

        public TimeSpan? KertVarakozas { get; private set; }

        public Task<IKuldesiZarolas?> MegszerezAsync(TimeSpan varakozas, CancellationToken cancellationToken)
        {
            KertVarakozas = varakozas;
            if (Foglalt)
            {
                return Task.FromResult<IKuldesiZarolas?>(null);
            }

            Fogva = true;
            return Task.FromResult<IKuldesiZarolas?>(new Zarolas(this));
        }

        private sealed class Zarolas(KamuZar zar) : IKuldesiZarolas
        {
            public ValueTask DisposeAsync()
            {
                zar.Fogva = false;
                zar.Elengedve = true;
                return ValueTask.CompletedTask;
            }
        }
    }

    private sealed class KamuFeladatok(KamuZar zar) : IKuldesFeladatRepository
    {
        public Queue<KivettFeladat> Sor { get; } = new();

        public List<(int Id, FeladatLezaras Lezaras, bool ZarAlatt)> Lezarasok { get; } = [];

        public string? KertPeldany { get; private set; }

        public bool ZarAlattKivett { get; private set; }

        public bool LezarEredmeny { get; set; } = true;

        public bool LezarasTokenMegszakitva { get; private set; }

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken)
        {
            KertPeldany = workerPeldany;
            ZarAlattKivett = zar.Fogva;
            return Task.FromResult(Sor.TryDequeue(out var f) ? f : null);
        }

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken)
        {
            Lezarasok.Add((kuldesFeladatId, lezaras, zar.Fogva));
            LezarasTokenMegszakitva = cancellationToken.IsCancellationRequested;
            return Task.FromResult(LezarEredmeny);
        }

        public Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuKuldesek : IKuldesLogRepository
    {
        public List<FeladatKuldes> Kuldesek { get; } = [];

        public int? KertAdatkor { get; private set; }

        public Exception? Hiba { get; set; }

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken)
        {
            KertAdatkor = adatkorId;
            return Hiba is null ? Task.FromResult<IReadOnlyList<FeladatKuldes>>([.. Kuldesek]) : Task.FromException<IReadOnlyList<FeladatKuldes>>(Hiba);
        }

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class KamuVegrehajto(FeladatTipus tipus, Func<CancellationToken, Task<FeladatLezaras>> muvelet) : IFeladatVegrehajto
    {
        public List<VegrehajtandoFeladat> Hivasok { get; } = [];

        public FeladatTipus Tipus => tipus;

        public Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
        {
            Hivasok.Add(feladat);
            return muvelet(cancellationToken);
        }
    }
}

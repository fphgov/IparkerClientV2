using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Tests.Idoszak;
using Iparker.Dwh.Core.Zarolas;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Indulas;

/// <summary>A megszakadt küldések felismerése (BR-55, FR-06, BR-70), kamu zárral és repókkal.</summary>
public sealed class MegszakadtFelismeresTests
{
    private static readonly DateTimeOffset _most = new(2026, 12, 31, 17, 0, 0, TimeSpan.Zero);

    private readonly KamuZar _zar = new();
    private readonly KamuKuldesek _kuldesek = new();
    private readonly KamuFeladatok _feladatok;

    public MegszakadtFelismeresTests()
    {
        _feladatok = new KamuFeladatok(_zar);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BR55_az_1es_es_2es_kuldes_901_re_valt_MegszakadtFelismeres_forrassal()
    {
        _kuldesek.Folyamatban.AddRange([Kuldes(10, Csomagelokeszites, 3), Kuldes(11, KuldesInditasa, 6)]);

        var eredmeny = await Felismero().FelismerAsync(TimeSpan.FromSeconds(1), Ct);

        Assert.False(eredmeny.ZarFoglaltVolt);
        Assert.Equal([new MegszakadtKuldes(10, 3, Csomagelokeszites), new MegszakadtKuldes(11, 6, KuldesInditasa)], eredmeny.Kuldesek);
        Assert.All(_kuldesek.Valtasok, v =>
        {
            Assert.Equal(Megszakadt, v.UjStatusz);
            Assert.Equal(ValtasForrasa.MegszakadtFelismeres, v.Forras);
            Assert.Equal(MegszakadtFelismeres.Uzenet, v.Uzenet);
            Assert.Equal(_most, v.Idopont);
        });
        Assert.Equal([(10, (int?)Csomagelokeszites), (11, KuldesInditasa)], _kuldesek.Valtasok.Select(v => (v.KuldesLogId, v.RegiStatusz)));
    }

    [Fact]
    public async Task BR55_a_futo_feladatok_lezarulnak_a_zar_alatt()
    {
        _feladatok.Lezarando.AddRange([5, 7]);

        var eredmeny = await Felismero().FelismerAsync(TimeSpan.Zero, Ct);

        Assert.Equal([5, 7], eredmeny.LezartFeladatok);
        Assert.Equal(MegszakadtFelismeres.Uzenet, _feladatok.Uzenet);
        Assert.True(_feladatok.ZarAlatt);
        Assert.True(_zar.Elengedve);
    }

    [Fact]
    public async Task BR55_BR70_foglalt_zarnal_semmi_nem_valtozik()
    {
        _zar.Foglalt = true;
        _kuldesek.Folyamatban.Add(Kuldes(10, KuldesInditasa, 3));
        _feladatok.Lezarando.Add(5);

        var eredmeny = await Felismero().FelismerAsync(TimeSpan.FromSeconds(10), Ct);

        Assert.Same(MegszakadtFelismeresEredmeny.ZarFoglalt, eredmeny);
        Assert.Equal(TimeSpan.FromSeconds(10), _zar.KertVarakozas);
        Assert.Empty(_kuldesek.Valtasok);
        Assert.Null(_feladatok.Uzenet);
    }

    [Fact]
    public async Task BR55_BR71_kozben_megvaltozott_allapot_utkozes_a_tobbi_kuldes_atvalt()
    {
        _kuldesek.Folyamatban.AddRange([Kuldes(10, KuldesInditasa, 3), Kuldes(11, Csomagelokeszites, 6)]);
        _kuldesek.Utkozo.Add(10);

        var eredmeny = await Felismero().FelismerAsync(TimeSpan.Zero, Ct);

        Assert.Equal([10], eredmeny.Utkozottek);
        Assert.Equal([new MegszakadtKuldes(11, 6, Csomagelokeszites)], eredmeny.Kuldesek);
        Assert.True(_zar.Elengedve);
    }

    [Fact]
    public async Task BR55_folyamatban_levo_kuldes_nelkul_ures_eredmeny()
    {
        var eredmeny = await Felismero().FelismerAsync(TimeSpan.Zero, Ct);

        Assert.False(eredmeny.ZarFoglaltVolt);
        Assert.Empty(eredmeny.Kuldesek);
        Assert.Empty(eredmeny.LezartFeladatok);
        Assert.Empty(eredmeny.Utkozottek);
    }

    [Fact]
    public void Konstruktor_null_ellenorzes()
    {
        var gep = new AllapotGep(new RogzitettIdo(_most));
        Assert.Throws<ArgumentNullException>(() => new MegszakadtFelismeres(null!, _kuldesek, _feladatok, gep));
        Assert.Throws<ArgumentNullException>(() => new MegszakadtFelismeres(_zar, null!, _feladatok, gep));
        Assert.Throws<ArgumentNullException>(() => new MegszakadtFelismeres(_zar, _kuldesek, null!, gep));
        Assert.Throws<ArgumentNullException>(() => new MegszakadtFelismeres(_zar, _kuldesek, _feladatok, null!));
    }

    private static KuldesLog Kuldes(int id, int statusz, int adatkor) =>
        new(id, new DateOnly(2026, 12, 30), new DateOnly(2026, 12, 30), 0, null, null, false, statusz, null, Guid.Empty.ToString("D"), null, null, adatkor, null);

    private MegszakadtFelismeres Felismero() => new(_zar, _kuldesek, _feladatok, new AllapotGep(new RogzitettIdo(_most)));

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
        public List<int> Lezarando { get; } = [];

        public string? Uzenet { get; private set; }

        public bool ZarAlatt { get; private set; }

        public Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken)
        {
            Uzenet = uzenet;
            ZarAlatt = zar.Fogva;
            return Task.FromResult<IReadOnlyList<int>>([.. Lezarando]);
        }

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuKuldesek : IKuldesLogRepository
    {
        public List<KuldesLog> Folyamatban { get; } = [];

        public List<AllapotValtas> Valtasok { get; } = [];

        public HashSet<int> Utkozo { get; } = [];

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KuldesLog>>([.. Folyamatban]);

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
        {
            if (Utkozo.Contains(valtas.KuldesLogId))
            {
                throw new AllapotUtkozesException(valtas.KuldesLogId, valtas.RegiStatusz!.Value);
            }

            Valtasok.Add(valtas);
            return Task.CompletedTask;
        }

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

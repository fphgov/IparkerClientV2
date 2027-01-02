using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Worker.Feldolgozas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A <c>LancIgazitas</c> végrehajtója (FR-21, BR-59d, T-3.11a): a lezárás, a naplóesemények (NFR-30: indoklás nincs a
/// naplóban) és a DI-regisztráció. A döntés a Core, a DB-s viselkedés az Infrastructure tesztjeiben.
/// </summary>
public sealed class LancIgazitasVegrehajtoTests : IDisposable
{
    private const string Indoklas = "titkos indoklás";

    private static readonly int _szallas = AdatkorLeirok.Szallas.AdatkorId;

    private readonly ListaNaplo _naplo = new();
    private readonly ILoggerFactory _naploGyar;
    private readonly FakeTimeProvider _ido = new(new DateTimeOffset(2026, 12, 18, 9, 0, 0, TimeSpan.Zero));
    private readonly KamuRepo _repo = new();

    public LancIgazitasVegrehajtoTests()
    {
        _naploGyar = LoggerFactory.Create(b => b.AddProvider(_naplo));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _naploGyar.Dispose();

    [Fact]
    public async Task BR59d_az_elonezet_Kesz_Information_esemennyel_indoklas_nelkul_a_naploban()
    {
        _repo.Kuldesek.AddRange(
        [
            K(10143, 8, 9, Sikeres, "DOC-10143"),
            K(10144, 10, 11, SikertelenFeltoltes, null),
        ]);

        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(null), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Contains(KuldesLogUjjlenyomat.Elotag, lezaras.Uzenet, StringComparison.Ordinal);
        var bejegyzes = Assert.Single(_naplo.Bejegyzesek);
        Assert.Equal((LogLevel.Information, LancIgazitasEsemenyek.Elonezet), (bejegyzes.Szint, bejegyzes.Esemeny));
        Assert.Contains("szallas", bejegyzes.Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("titkos", bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR59d_nem_javithato_elonezet_Hibas_Warning_esemennyel()
    {
        _repo.Kuldesek.Add(K(10143, 8, 9, Sikeres, "DOC-10143"));

        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(null), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Equal((LogLevel.Warning, LancIgazitasEsemenyek.NemJavithato), (_naplo.Bejegyzesek[0].Szint, _naplo.Bejegyzesek[0].Esemeny));
    }

    [Fact]
    public async Task BR59d_hianyzo_elonezetre_a_vegrehajtas_Hibas_Warning_esemennyel()
    {
        var lezaras = await Vegrehajto().VegrehajtAsync(Feladat(404), Ct);

        Assert.False(lezaras.Sikeres);
        var bejegyzes = Assert.Single(_naplo.Bejegyzesek);
        Assert.Equal((LogLevel.Warning, LancIgazitasEsemenyek.ErvenytelenElonezet), (bejegyzes.Szint, bejegyzes.Esemeny));
        Assert.DoesNotContain("titkos", bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(LancIgazitasKimenet.Vegrehajtva, LogLevel.Information, LancIgazitasEsemenyek.Vegrehajtva)]
    [InlineData(LancIgazitasKimenet.ElavultElonezet, LogLevel.Warning, LancIgazitasEsemenyek.ElavultElonezet)]
    public void BR59d_a_vegrehajtas_kimenetei_stabil_esemennyel(LancIgazitasKimenet kimenet, LogLevel szint, int esemeny)
    {
        LancIgazitasEsemenyek.Naploz(_naploGyar.CreateLogger("t"), 9, new LancIgazitasEredmeny(kimenet, _szallas, "x", 8, 10144));

        Assert.Equal((szint, esemeny), (_naplo.Bejegyzesek[0].Szint, _naplo.Bejegyzesek[0].Esemeny));
    }

    [Fact]
    public void T311a_a_LancIgazitas_vegrehajto_regisztralva()
    {
        using var host = TesztHost.Epit();

        var vegrehajto = Assert.Single(host.Services.GetServices<IFeladatVegrehajto>(), v => v.Tipus == FeladatTipus.LancIgazitas);
        Assert.IsType<LancIgazitasVegrehajto>(vegrehajto);
    }

    private static KuldesAllapot K(int id, int nap1, int nap2, int statusz, string? documentId) =>
        new(id, new KuldesiIdoszak(new DateOnly(2026, 12, nap1), new DateOnly(2026, 12, nap2)), statusz, "c" + id, documentId);

    private static VegrehajtandoFeladat Feladat(int? elonezetId) => new(
        9,
        new FeladatKeres(
            FeladatTipus.LancIgazitas,
            FeladatForras.Kezi,
            _szallas,
            Indoklas,
            null,
            new DateOnly(2026, 12, 10),
            new DateOnly(2026, 12, 11),
            IntervallumForrasa.SupportKozles,
            elonezetId),
        new KuldesiIdoszak(new DateOnly(2026, 12, 10), new DateOnly(2026, 12, 11)));

    private LancIgazitasVegrehajto Vegrehajto() => new(
        new KeziLancIgazitas(_repo, new KamuFeladatok(), new EgyeztetesSzabaly(new AllapotGep(_ido)), new KamuHibaNaplo()),
        _naploGyar.CreateLogger<LancIgazitasVegrehajto>());

    private sealed class KamuRepo : IEgyeztetesRepository
    {
        public List<KuldesAllapot> Kuldesek { get; } = [];

        public Task<IReadOnlyList<KuldesAllapot>> EgyeztetesKuldesekAsync(int adatkorId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<KuldesAllapot>>([.. Kuldesek]);

        public Task<int> MaiEgyeztetesekSzamaAsync(int adatkorId, DateOnly nap, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task EgyeztetestVegrehajtAsync(EgyeztetesDontes.Javitas javitas, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuFeladatok : IKuldesFeladatRepository
    {
        public Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken) => Task.FromResult<TaroltFeladat?>(null);

        public Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuHibaNaplo : IHibaNaplo
    {
        public Task RogzitAsync(HibaBejegyzes bejegyzes, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

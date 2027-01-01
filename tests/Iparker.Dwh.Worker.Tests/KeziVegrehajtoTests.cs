using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Infrastructure.Kapcsolatteszt;
using Iparker.Dwh.Worker.Feldolgozas;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Time.Testing;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A nem küldő kézi feladattípusok végrehajtói (T-3.11): <c>KuldesLezarasa</c> (FR-15) és <c>Kapcsolatteszt</c> (FR-16):
/// a lezárás, a naplóesemények (NFR-30) és a DI-regisztráció. A DB-s viselkedés az Infrastructure tesztjeiben.
/// </summary>
public sealed class KeziVegrehajtoTests : IDisposable
{
    private readonly ListaNaplo _naplo = new();
    private readonly ILoggerFactory _naploGyar;
    private readonly FakeTimeProvider _ido = new(new DateTimeOffset(2027, 1, 1, 20, 0, 0, TimeSpan.Zero));

    public KeziVegrehajtoTests()
    {
        _naploGyar = LoggerFactory.Create(b => b.AddProvider(_naplo));
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    public void Dispose() => _naploGyar.Dispose();

    [Fact]
    public async Task FR15_a_megszakadt_kuldes_lezarasa_Kesz_Information_esemennyel_indoklas_nelkul_a_naploban()
    {
        var kuldesek = new KamuKuldesek(Megszakadt);

        var lezaras = await LezarasVegrehajto(kuldesek).VegrehajtAsync(LezarasFeladat(12, "titkos indoklás"), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(12, lezaras.KuldesLogId);
        Assert.Equal(Elvetve, Assert.Single(kuldesek.Valtasok).UjStatusz);
        var bejegyzes = Assert.Single(_naplo.Bejegyzesek);
        Assert.Equal((LogLevel.Information, KuldesLezarasEsemenyek.Lezarva), (bejegyzes.Szint, bejegyzes.Esemeny));
        Assert.DoesNotContain("titkos", bejegyzes.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR15_nem_lezarhato_kuldes_Hibas_Warning_esemennyel()
    {
        var lezaras = await LezarasVegrehajto(new KamuKuldesek(Sikeres)).VegrehajtAsync(LezarasFeladat(12, "indok"), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Equal((LogLevel.Warning, KuldesLezarasEsemenyek.NemZarhatoLe), (_naplo.Bejegyzesek[0].Szint, _naplo.Bejegyzesek[0].Esemeny));
    }

    [Fact]
    public async Task FR15_kuldes_nelkul_Hibas_valtas_nelkul()
    {
        var kuldesek = new KamuKuldesek(Megszakadt);

        var lezaras = await LezarasVegrehajto(kuldesek).VegrehajtAsync(LezarasFeladat(null, "indok"), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Empty(kuldesek.Valtasok);
    }

    [Fact]
    public async Task FR16_lepesenkent_stabil_esemeny_az_eredmeny_mentve_a_peldany_soraba()
    {
        var repo = new KamuKapcsolattesztRepo(vanSor: true);

        var lezaras = await TesztVegrehajto(repo, ProbaEredmeny.Ok("db"), ProbaEredmeny.Hiba("dep"), ProbaEredmeny.Ok("dwh"))
            .VegrehajtAsync(KapcsolattesztFeladat(), Ct);

        Assert.False(lezaras.Sikeres);
        Assert.Equal(
            [
                (LogLevel.Information, KapcsolattesztEsemenyek.LepesRendben),
                (LogLevel.Warning, KapcsolattesztEsemenyek.LepesHiba),
                (LogLevel.Information, KapcsolattesztEsemenyek.LepesRendben),
            ],
            _naplo.Bejegyzesek.Select(b => (b.Szint, b.Esemeny)));
        var (peldany, json) = Assert.Single(repo.Mentesek);
        Assert.Equal("gep1", peldany);
        Assert.Contains("\"KuldesFeladatId\":5", json, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR16_sor_nelkuli_peldanynal_Warning_es_az_uzenet_jelzi()
    {
        var lezaras = await TesztVegrehajto(new KamuKapcsolattesztRepo(vanSor: false), ProbaEredmeny.Ok("db"), ProbaEredmeny.Ok("dep"), ProbaEredmeny.Ok("dwh"))
            .VegrehajtAsync(KapcsolattesztFeladat(), Ct);

        Assert.True(lezaras.Sikeres);
        Assert.EndsWith(KapcsolattesztVegrehajto.NincsMentveUzenet, lezaras.Uzenet, StringComparison.Ordinal);
        Assert.Equal((LogLevel.Warning, KapcsolattesztEsemenyek.NincsMentve), (_naplo.Bejegyzesek[^1].Szint, _naplo.Bejegyzesek[^1].Esemeny));
    }

    [Fact]
    public void T311_a_KuldesLezarasa_vegrehajto_es_a_kapcsolatteszt_DB_es_Deperson_probaja_regisztralva()
    {
        using var host = TesztHost.Epit();

        var vegrehajtok = host.Services.GetServices<IFeladatVegrehajto>().ToList();
        Assert.Single(vegrehajtok, v => v is KuldesLezarasaVegrehajto);

        // A Kapcsolatteszt a DWH-lépéssel együtt, a T-2.5-ben kerül be; addig NincsVegrehajto.
        Assert.DoesNotContain(vegrehajtok, v => v.Tipus == FeladatTipus.Kapcsolatteszt);
        var probak = host.Services.GetServices<IKapcsolatProba>().ToList();
        Assert.Equal([KapcsolattesztLepes.Adatbazis, KapcsolattesztLepes.Deperson], probak.Select(p => p.Lepes).Order());
        Assert.Contains(probak, p => p is HttpDepersonProba);
        Assert.NotNull(host.Services.GetRequiredService<IKapcsolattesztRepository>());
    }

    private static VegrehajtandoFeladat LezarasFeladat(int? kuldesLogId, string indoklas) =>
        new(9, new FeladatKeres(FeladatTipus.KuldesLezarasa, FeladatForras.Kezi, Indoklas: indoklas, KuldesLogId: kuldesLogId), null);

    private static VegrehajtandoFeladat KapcsolattesztFeladat() =>
        new(5, new FeladatKeres(FeladatTipus.Kapcsolatteszt, FeladatForras.Kezi), null);

    private KuldesLezarasaVegrehajto LezarasVegrehajto(KamuKuldesek kuldesek) =>
        new(new MegszakadtKuldesLezaras(kuldesek, new AllapotGep(_ido)), _naploGyar.CreateLogger<KuldesLezarasaVegrehajto>());

    private KapcsolattesztVegrehajto TesztVegrehajto(KamuKapcsolattesztRepo repo, ProbaEredmeny db, ProbaEredmeny dep, ProbaEredmeny dwh) =>
        new(
            new KapcsolattesztFuttatas(
                [new KamuProba(KapcsolattesztLepes.Adatbazis, db), new KamuProba(KapcsolattesztLepes.Deperson, dep), new KamuProba(KapcsolattesztLepes.Dwh, dwh)],
                _ido,
                TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest")),
            repo,
            "gep1",
            _naploGyar.CreateLogger<KapcsolattesztVegrehajto>());

    private sealed class KamuProba(KapcsolattesztLepes lepes, ProbaEredmeny eredmeny) : IKapcsolatProba
    {
        public KapcsolattesztLepes Lepes => lepes;

        public Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken) => Task.FromResult(eredmeny);
    }

    private sealed class KamuKapcsolattesztRepo(bool vanSor) : IKapcsolattesztRepository
    {
        public List<(string Peldany, string Json)> Mentesek { get; } = [];

        public Task<IsmertDokumentum?> UtolsoDokumentumAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> EredmenytMentAsync(string peldany, string json, CancellationToken cancellationToken)
        {
            Mentesek.Add((peldany, json));
            return Task.FromResult(vanSor);
        }
    }

    private sealed class KamuKuldesek(int allapot) : IKuldesLogRepository
    {
        public List<AllapotValtas> Valtasok { get; } = [];

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) =>
            Task.FromResult<KuldesLog?>(new KuldesLog(kuldesLogId, new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31), 0, null, null, false, allapot, null, "g", null, null, 3, null));

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
        {
            Valtasok.Add(valtas);
            return Task.CompletedTask;
        }

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}

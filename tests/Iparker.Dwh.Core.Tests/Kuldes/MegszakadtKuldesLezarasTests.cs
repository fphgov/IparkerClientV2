using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Time.Testing;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Kuldes;

/// <summary>A megszakadt küldés kézi lezárása (FR-15, 6.9, BR-52, BR-53); a valós DB-s eset az Infrastructure tesztjeiben.</summary>
public sealed class MegszakadtKuldesLezarasTests
{
    private readonly FakeTimeProvider _ido = new(new DateTimeOffset(2027, 1, 1, 20, 0, 0, TimeSpan.Zero));

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FR15_BR52_a_901_es_kuldes_902_lesz_AdminLezaras_forrassal_az_indoklassal()
    {
        var repo = new KamuKuldesek(Megszakadt);

        var eredmeny = await Lezaras(repo).LezarAsync(10, "  a DWH nem ismeri  ", 7, Ct);

        Assert.Equal(new KuldesLezarasEredmeny(10, KuldesLezarasKimenet.Lezarva, Elvetve), eredmeny);
        var valtas = Assert.Single(repo.Valtasok);
        Assert.Equal(
            (10, (int?)Megszakadt, Elvetve, ValtasForrasa.AdminLezaras, (int?)7, "[AdminLezaras] Kézi lezárás (FR-15). Indoklás: a DWH nem ismeri"),
            (valtas.KuldesLogId, valtas.RegiStatusz, valtas.UjStatusz, valtas.Forras, valtas.KuldesFeladatId, valtas.EsemenyUzenet));
        var lezaras = eredmeny.Lezaras();
        Assert.True(lezaras.Sikeres);
        Assert.Equal(10, lezaras.KuldesLogId);
    }

    [Fact]
    public async Task FR15_BR53_nem_901_es_kuldes_nem_valt()
    {
        var repo = new KamuKuldesek(Bizonytalan);

        var eredmeny = await Lezaras(repo).LezarAsync(10, "indok", 7, Ct);

        Assert.Equal(new KuldesLezarasEredmeny(10, KuldesLezarasKimenet.NemZarhatoLe, Bizonytalan), eredmeny);
        Assert.Empty(repo.Valtasok);
        Assert.False(eredmeny.Lezaras().Sikeres);
        Assert.Contains("903", eredmeny.Lezaras().Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR15_BR53_ha_az_allapot_kozben_megvaltozott_nem_zarhato_le_az_uj_allapottal()
    {
        var repo = new KamuKuldesek(Megszakadt) { UtkozesUtan = Feltoltve };

        var eredmeny = await Lezaras(repo).LezarAsync(10, "indok", 7, Ct);

        Assert.Equal(new KuldesLezarasEredmeny(10, KuldesLezarasKimenet.NemZarhatoLe, Feltoltve), eredmeny);
    }

    [Fact]
    public async Task FR15_hianyzo_kuldes_hibas_kuldes_nelkul()
    {
        var eredmeny = await Lezaras(new KamuKuldesek(null)).LezarAsync(10, "indok", 7, Ct);

        Assert.Equal(KuldesLezarasKimenet.NincsKuldes, eredmeny.Kimenet);
        Assert.Null(eredmeny.Lezaras().KuldesLogId);
    }

    [Fact]
    public void FR15_indoklas_nelkul_csak_az_elotag()
    {
        Assert.Equal("Kézi lezárás (FR-15).", MegszakadtKuldesLezaras.EsemenyUzenet("  "));
    }

    private MegszakadtKuldesLezaras Lezaras(KamuKuldesek repo) => new(repo, new AllapotGep(_ido));

    private sealed class KamuKuldesek(int? allapot) : IKuldesLogRepository
    {
        private int? _allapot = allapot;

        public int? UtkozesUtan { get; init; }

        public List<AllapotValtas> Valtasok { get; } = [];

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) =>
            Task.FromResult(_allapot is { } a
                ? new KuldesLog(kuldesLogId, new DateOnly(2026, 12, 31), new DateOnly(2026, 12, 31), 0, null, null, false, a, null, "g", null, null, 3, null)
                : null);

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
        {
            if (UtkozesUtan is { } uj)
            {
                _allapot = uj;
                throw new AllapotUtkozesException(valtas.KuldesLogId, valtas.RegiStatusz!.Value);
            }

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

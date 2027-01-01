using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Core.Tests.Kuldes;

/// <summary>
/// A feltöltés újrapróbálása és időkorlátja (BR-57, BR-60, BR-61, BR-61a) kamu kísérlettel és <see cref="FakeTimeProvider"/>-rel:
/// a várakozások, a kimenet (3 / 60 / 903) és a leállítás.
/// </summary>
public sealed class UjraprobaloFeltoltoTests
{
    private static readonly DateTimeOffset _kezdet = new(2027, 1, 1, 1, 30, 0, TimeSpan.Zero);
    private static readonly TimeSpan _idokorlat = TimeSpan.FromSeconds(300);

    private static readonly FeltoltesMetaadat _metaadat = FeltoltesMetaadat.Letrehoz(
        AdatkorLeirok.Szallas,
        "iparker_szallas_735638_735638_20261229_20261231.tar.gz",
        new KuldesBeallitasok("735638", "735638", "1.0", "1.0.622.0"),
        Guid.Parse("7f1d2c3b-4a59-4e6f-8a7b-9c0d1e2f3a4b"),
        new DateTime(2027, 1, 1, 2, 30, 0),
        new KuldesiIdoszak(new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 31)),
        "0123456789abcdef0123456789abcdef");

    private static readonly FeltoltesKiserletEredmeny _idotullepes = new FeltoltesKiserletEredmeny.ValaszNelkul("időtúllépés");
    private static readonly FeltoltesKiserletEredmeny _dns = new FeltoltesKiserletEredmeny.NemJutottEl(HibaJelleg.HalozatiHiba, "DNS");
    private static readonly FeltoltesKiserletEredmeny _atvett = new FeltoltesKiserletEredmeny.Atvett("DOC-7", 120);
    private static readonly FeltoltesKiserletEredmeny _marLetezik = new FeltoltesKiserletEredmeny.Valaszolt(HibaJelleg.SoapUzletiFault, null, "A csomag már létezik.");

    private readonly FakeTimeProvider _ido = new(_kezdet);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task BR61_atmeneti_hiba_utan_2_4_8_16_mp_varakozassal_ujraprobal_ugyanazzal_a_metaadattal()
    {
        var kiserlet = new KamuKiserlet(_ido, _idotullepes, _dns, _idotullepes, _dns, _atvett);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, new byte[] { 1 }, Ct));

        Assert.Equal(new FeltoltesEredmeny.Atvett("DOC-7", 120), eredmeny);
        Assert.Equal([2, 4, 8, 16], kiserlet.Varakozasok());
        Assert.All(kiserlet.Hivasok, h => Assert.Same(_metaadat, h.Metaadat));
    }

    [Fact]
    public void BR61_a_varakozas_felso_korlatja_300_mp()
    {
        Assert.Equal(
            [2, 4, 8, 16, 32, 64, 128, 256, 300, 300, 300],
            Enumerable.Range(1, 11).Select(n => FeltoltesUjraprobalas.Varakozas(n).TotalSeconds));
        Assert.Equal(300, FeltoltesUjraprobalas.Varakozas(int.MaxValue).TotalSeconds);
        Assert.Throws<ArgumentOutOfRangeException>(() => FeltoltesUjraprobalas.Varakozas(0));
    }

    [Fact]
    public async Task BR57_minden_kiserlet_valasz_nelkul_903_nem_60()
    {
        var kiserlet = new KamuKiserlet(_ido, _idotullepes);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        var bizonytalan = Assert.IsType<FeltoltesEredmeny.Bizonytalan>(eredmeny);
        Assert.Equal(5, kiserlet.Hivasok.Count);
        Assert.Contains("5 kísérlet, ebből 5 válasz nélkül", bizonytalan.Ok, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR61_ha_egyik_kiserlet_sem_jutott_el_a_szerverig_60()
    {
        var kiserlet = new KamuKiserlet(_ido, _dns);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 3).FeltoltAsync(_metaadat, null, Ct));

        Assert.IsType<FeltoltesEredmeny.NemJutottEl>(eredmeny);
        Assert.Equal(3, kiserlet.Hivasok.Count);
    }

    [Fact]
    public async Task BR61_ha_legalabb_egy_kiserlet_valasz_nelkul_maradt_903()
    {
        var kiserlet = new KamuKiserlet(_ido, _dns, _idotullepes, _dns);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 3).FeltoltAsync(_metaadat, null, Ct));

        Assert.IsType<FeltoltesEredmeny.Bizonytalan>(eredmeny);
    }

    [Fact]
    public async Task BR60b_valasz_nelkuli_kiserlet_utani_mar_letezik_a_csomag_valoszinuleg_megerkezett()
    {
        var kiserlet = new KamuKiserlet(_ido, _idotullepes, _marLetezik);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        var marLetezik = Assert.IsType<FeltoltesEredmeny.MarLetezik>(eredmeny);
        Assert.True(marLetezik.ElozoKiserletValaszNelkul);
        Assert.Equal(2, kiserlet.Hivasok.Count);
        Assert.Contains("A csomag már létezik.", marLetezik.Ok, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR60b_elso_valaszra_mar_letezik_csomagnev_utkozes_ujraprobalas_nelkul()
    {
        var kiserlet = new KamuKiserlet(_ido, _marLetezik);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        var marLetezik = Assert.IsType<FeltoltesEredmeny.MarLetezik>(eredmeny);
        Assert.False(marLetezik.ElozoKiserletValaszNelkul);
        Assert.Single(kiserlet.Hivasok);
    }

    [Fact]
    public async Task BR60b_a_szerverig_el_nem_jutott_kiserlet_utani_mar_letezik_is_csomagnev_utkozes()
    {
        var kiserlet = new KamuKiserlet(_ido, _dns, _marLetezik);

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        Assert.False(Assert.IsType<FeltoltesEredmeny.MarLetezik>(eredmeny).ElozoKiserletValaszNelkul);
        Assert.Equal(2, kiserlet.Hivasok.Count);
    }

    [Fact]
    public async Task BR57_BR60b_valasz_nelkuli_kiserlet_utan_mas_fault_903_marad()
    {
        var kiserlet = new KamuKiserlet(_ido, _idotullepes, new FeltoltesKiserletEredmeny.Valaszolt(HibaJelleg.SoapUzletiFault, null, "Hibás fájl név"));

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        Assert.IsType<FeltoltesEredmeny.Bizonytalan>(eredmeny);
        Assert.Equal(2, kiserlet.Hivasok.Count);
    }

    [Fact]
    public async Task BR60b_a_mar_letezik_szoveg_csak_uzleti_faultkent_szamit()
    {
        var kiserlet = new KamuKiserlet(_ido, new FeltoltesKiserletEredmeny.Valaszolt(HibaJelleg.HttpStatusz, 400, "A csomag már létezik."));

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        Assert.IsType<FeltoltesEredmeny.Elutasitva>(eredmeny);
    }

    [Theory]
    [InlineData(HibaJelleg.SoapUzletiFault, null)]
    [InlineData(HibaJelleg.HttpStatusz, 400)]
    [InlineData(HibaJelleg.Hitelesites, null)]
    public async Task BR60_nem_atmeneti_valaszra_nincs_ujraprobalas_60(HibaJelleg jelleg, int? statusz)
    {
        var kiserlet = new KamuKiserlet(_ido, new FeltoltesKiserletEredmeny.Valaszolt(jelleg, statusz, "Hibás fájl név"));

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        var elutasitva = Assert.IsType<FeltoltesEredmeny.Elutasitva>(eredmeny);
        Assert.Single(kiserlet.Hivasok);
        Assert.Contains("Hibás fájl név", elutasitva.Ok, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR65e_TLS_hiba_nem_jut_el_nincs_ujraprobalas_60()
    {
        var kiserlet = new KamuKiserlet(_ido, new FeltoltesKiserletEredmeny.NemJutottEl(HibaJelleg.Hitelesites, "ismeretlen gyökér"));

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, Ct));

        Assert.IsType<FeltoltesEredmeny.NemJutottEl>(eredmeny);
        Assert.Single(kiserlet.Hivasok);
    }

    [Fact]
    public async Task BR60_csupa_5xx_valasz_ujraprobalva_60_a_statusszal()
    {
        var kiserlet = new KamuKiserlet(_ido, new FeltoltesKiserletEredmeny.Valaszolt(HibaJelleg.HttpStatusz, 503, "Service Unavailable"));

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 4).FeltoltAsync(_metaadat, null, Ct));

        var elutasitva = Assert.IsType<FeltoltesEredmeny.Elutasitva>(eredmeny);
        Assert.Equal(4, kiserlet.Hivasok.Count);
        Assert.Contains("HTTP 503", elutasitva.Ok, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR61a_a_fuggo_kiserletet_az_idokorlat_szakitja_meg_es_valasz_nelkulinek_szamit()
    {
        var kiserlet = new KamuKiserlet(_ido, null, _atvett) { Varakozik = true };

        var feltoltes = Feltolto(kiserlet, 2).FeltoltAsync(_metaadat, null, Ct);

        // Az időkorlát előtt az első kísérlet még fut.
        _ido.Advance(_idokorlat - TimeSpan.FromSeconds(1));
        Assert.False(feltoltes.IsCompleted);
        Assert.Single(kiserlet.Hivasok);

        var eredmeny = await FuttatAsync(feltoltes);

        // Az első kísérlet a 300 mp-es időkorlátnál szakad meg, utána legalább 2 mp várakozás.
        Assert.IsType<FeltoltesEredmeny.Atvett>(eredmeny);
        Assert.True(Assert.Single(kiserlet.Varakozasok()) >= 302);
    }

    [Fact]
    public async Task BR61a_csak_idokorlattal_vegzodo_kiserletek_903()
    {
        var kiserlet = new KamuKiserlet(_ido, [null]) { Varakozik = true };

        var eredmeny = await FuttatAsync(Feltolto(kiserlet, 2).FeltoltAsync(_metaadat, null, Ct));

        var bizonytalan = Assert.IsType<FeltoltesEredmeny.Bizonytalan>(eredmeny);
        Assert.Contains("időkorlát (300 mp) lejárt", bizonytalan.Ok, StringComparison.Ordinal);
    }

    [Fact]
    public async Task Leallitaskor_a_varakozas_megszakad_es_a_megszakitas_a_hivohoz_jut()
    {
        using var cts = new CancellationTokenSource();
        var kiserlet = new KamuKiserlet(_ido, _idotullepes);
        var feltoltes = Feltolto(kiserlet, 5).FeltoltAsync(_metaadat, null, cts.Token);

        _ido.Advance(TimeSpan.FromSeconds(1));
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => feltoltes);
        Assert.Single(kiserlet.Hivasok);
    }

    [Fact]
    public void A_beallitasok_ervenyesek_kell_legyenek()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeltoltesUjraprobalas(0, _idokorlat));
        Assert.Throws<ArgumentOutOfRangeException>(() => new FeltoltesUjraprobalas(1, TimeSpan.Zero));
    }

    private UjraprobaloFeltolto Feltolto(IDwhFeltoltesKiserlet kiserlet, int max) => new(kiserlet, new FeltoltesUjraprobalas(max, _idokorlat), _ido);

    // A kamu idő léptetése, amíg a feltöltés be nem fejeződik.
    private async Task<T> FuttatAsync<T>(Task<T> feladat)
    {
        for (var i = 0; i < 100_000 && !feladat.IsCompleted; i++)
        {
            _ido.Advance(TimeSpan.FromSeconds(1));
            await Task.Yield();
        }

        return await feladat;
    }

    // Sorban adja az eredményeket, az utolsót ismétli; null: végtelen várakozás (Varakozik) a megszakításig.
    private sealed class KamuKiserlet(FakeTimeProvider ido, params FeltoltesKiserletEredmeny?[] eredmenyek) : IDwhFeltoltesKiserlet
    {
        public List<(FeltoltesMetaadat Metaadat, DateTimeOffset Idopont)> Hivasok { get; } = [];

        public bool Varakozik { get; init; }

        public IReadOnlyList<double> Varakozasok() =>
            [.. Hivasok.Zip(Hivasok.Skip(1), (a, b) => (b.Idopont - a.Idopont).TotalSeconds)];

        public async Task<FeltoltesKiserletEredmeny> KiserelAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken)
        {
            var sorszam = Hivasok.Count;
            Hivasok.Add((metaadat, ido.GetUtcNow()));
            var eredmeny = eredmenyek[Math.Min(sorszam, eredmenyek.Length - 1)];
            if (eredmeny is null && Varakozik)
            {
                await Task.Delay(Timeout.InfiniteTimeSpan, ido, cancellationToken);
            }

            return eredmeny ?? throw new InvalidOperationException("Nincs eredmény.");
        }
    }
}

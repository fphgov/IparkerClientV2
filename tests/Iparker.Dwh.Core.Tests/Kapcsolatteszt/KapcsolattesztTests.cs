using System.Text.Json;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Core.Statusz;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Core.Tests.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt (FR-16, SPEC 0.27): a lépések sorrendje és időkorlátja, a DWH-lépés, a <c>WorkerAllapot</c> JSON-ja
/// és a feladat lezárása.
/// </summary>
public sealed class KapcsolattesztTests
{
    // 2027-01-01 20:00 UTC = 21:00 Budapest.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 20, 0, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    private readonly FakeTimeProvider _ido = new(_most);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task FR16_a_lepesek_sorrendben_futnak_egy_hiba_nem_allitja_meg_a_tobbit()
    {
        var sorrend = new List<KapcsolattesztLepes>();
        var futtatas = Futtatas(
            new KamuProba(KapcsolattesztLepes.Dwh, ProbaEredmeny.Ok("dwh"), sorrend),
            new KamuProba(KapcsolattesztLepes.Adatbazis, ProbaEredmeny.Hiba("db"), sorrend),
            new KamuProba(KapcsolattesztLepes.Deperson, ProbaEredmeny.Ok("dep"), sorrend));

        var eredmeny = await futtatas.FuttatAsync(7, Ct);

        Assert.Equal([KapcsolattesztLepes.Adatbazis, KapcsolattesztLepes.Deperson, KapcsolattesztLepes.Dwh], sorrend);
        Assert.Equal([false, true, true], eredmeny.Lepesek.Select(l => l.Rendben));
        Assert.False(eredmeny.Rendben);
        Assert.Equal((7, new DateTimeOffset(2027, 1, 1, 21, 0, 0, TimeSpan.FromHours(1))), (eredmeny.KuldesFeladatId, eredmeny.Idopont));
    }

    [Fact]
    public async Task FR16_a_lepes_idokorlatja_utan_idotullepes_es_a_kovetkezo_lepes_fut()
    {
        var futtatas = Futtatas(
            new KamuProba(KapcsolattesztLepes.Adatbazis, ProbaEredmeny.Ok("db")),
            new LogoProba(KapcsolattesztLepes.Deperson),
            new KamuProba(KapcsolattesztLepes.Dwh, ProbaEredmeny.Ok("dwh")));

        var futas = futtatas.FuttatAsync(7, Ct);
        while (!futas.IsCompleted)
        {
            _ido.Advance(TimeSpan.FromSeconds(1));
            await Task.Yield();
        }

        var eredmeny = await futas;

        var deperson = eredmeny.Lepesek[1];
        Assert.Equal((false, "Időtúllépés (30 mp)."), (deperson.Rendben, deperson.Uzenet));
        Assert.InRange(deperson.IdotartamMs, 30_000, 31_000);
        Assert.True(eredmeny.Lepesek[2].Rendben);
    }

    [Fact]
    public async Task FR16_a_worker_leallitasa_nem_idotullepes_hanem_megszakitas()
    {
        using var leallitas = new CancellationTokenSource();
        var futtatas = Futtatas(
            new KamuProba(KapcsolattesztLepes.Adatbazis, ProbaEredmeny.Ok("db")),
            new LogoProba(KapcsolattesztLepes.Deperson),
            new KamuProba(KapcsolattesztLepes.Dwh, ProbaEredmeny.Ok("dwh")));

        var futas = futtatas.FuttatAsync(7, leallitas.Token);
        await leallitas.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => futas);
    }

    [Fact]
    public void FR16_minden_lepeshez_pontosan_egy_proba_kell()
    {
        Assert.Throws<ArgumentException>(() => Futtatas(
            new KamuProba(KapcsolattesztLepes.Adatbazis, ProbaEredmeny.Ok("db")),
            new KamuProba(KapcsolattesztLepes.Deperson, ProbaEredmeny.Ok("dep"))));
        Assert.Throws<ArgumentException>(() => Futtatas(
            new KamuProba(KapcsolattesztLepes.Adatbazis, ProbaEredmeny.Ok("db")),
            new KamuProba(KapcsolattesztLepes.Adatbazis, ProbaEredmeny.Ok("db")),
            new KamuProba(KapcsolattesztLepes.Deperson, ProbaEredmeny.Ok("dep")),
            new KamuProba(KapcsolattesztLepes.Dwh, ProbaEredmeny.Ok("dwh"))));
    }

    [Fact]
    public void SPEC027_a_JSON_a_rogzitett_semat_koveti_ekezetek_kodolas_nelkul()
    {
        var eredmeny = new KapcsolattesztEredmeny(
            new DateTimeOffset(2027, 1, 1, 21, 0, 0, TimeSpan.FromHours(1)),
            12,
            [
                new LepesEredmeny(KapcsolattesztLepes.Adatbazis, true, 35, "Az adatbázis elérhető."),
                new LepesEredmeny(KapcsolattesztLepes.Deperson, false, 2001, "A Deperson nem érhető el (ConnectionError)."),
            ]);

        Assert.Equal(
            """{"Idopont":"2027-01-01T21:00:00+01:00","KuldesFeladatId":12,"Rendben":false,"Lepesek":[{"Nev":"Adatbazis","Rendben":true,"IdotartamMs":35,"Uzenet":"Az adatbázis elérhető."},{"Nev":"Deperson","Rendben":false,"IdotartamMs":2001,"Uzenet":"A Deperson nem érhető el (ConnectionError)."}]}""",
            eredmeny.Json());
        using var json = JsonDocument.Parse(eredmeny.Json());
        Assert.Equal(JsonValueKind.Object, json.RootElement.ValueKind);
    }

    [Fact]
    public void FR16_a_lezaras_kesz_ha_minden_lepes_rendben_egyebkent_hibas()
    {
        LepesEredmeny[] jo = [new(KapcsolattesztLepes.Adatbazis, true, 1, "ok"), new(KapcsolattesztLepes.Dwh, true, 2, "ok")];

        var kesz = new KapcsolattesztEredmeny(_most, 1, jo).Lezaras();
        var hibas = new KapcsolattesztEredmeny(_most, 1, [jo[0], jo[1] with { Rendben = false, Uzenet = "nem válaszolt" }]).Lezaras();

        Assert.True(kesz.Sikeres);
        Assert.Equal("Adatbazis: rendben (1 ms) – ok; Dwh: rendben (2 ms) – ok", kesz.Uzenet);
        Assert.False(hibas.Sikeres);
        Assert.EndsWith("Dwh: HIBA (2 ms) – nem válaszolt", hibas.Uzenet, StringComparison.Ordinal);
        Assert.Null(hibas.KuldesLogId);
    }

    [Fact]
    public async Task FR16_a_DWH_lepes_a_legutobbi_ismert_documentIdt_kerdezi_egyszer()
    {
        var dwh = new KamuDwh(new StatuszValasz.Megjott("0: feldolgozás alatt"));
        var proba = new DwhKapcsolatProba(new KamuRepo(new IsmertDokumentum(42, "DOC-42")), dwh);

        var eredmeny = await proba.ProbaAsync(Ct);

        Assert.Equal(ProbaEredmeny.Ok("A DWH válaszolt (KuldesLogId 42, státuszkód 0)."), eredmeny);
        Assert.Equal(["DOC-42"], dwh.DocumentIdk);
    }

    [Fact]
    public async Task FR16_a_DWH_lepes_sikertelen_lekerdezese_hiba_a_jelleggel()
    {
        var dwh = new KamuDwh(new StatuszValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.HttpStatusz, 503, "Service Unavailable")));
        var proba = new DwhKapcsolatProba(new KamuRepo(new IsmertDokumentum(42, "DOC-42")), dwh);

        var eredmeny = await proba.ProbaAsync(Ct);

        Assert.Equal(ProbaEredmeny.Hiba("A DWH nem válaszolt (KuldesLogId 42): HttpStatusz HTTP 503, Service Unavailable"), eredmeny);
        Assert.Single(dwh.DocumentIdk);
    }

    [Fact]
    public async Task FR16_SPEC027_ismert_documentId_nelkul_a_DWH_lepes_nem_vegezheto()
    {
        var dwh = new KamuDwh(new StatuszValasz.Megjott("50"));

        var eredmeny = await new DwhKapcsolatProba(new KamuRepo(null), dwh).ProbaAsync(Ct);

        Assert.Equal(ProbaEredmeny.Hiba(DwhKapcsolatProba.NincsDokumentumUzenet), eredmeny);
        Assert.Empty(dwh.DocumentIdk);
    }

    private KapcsolattesztFuttatas Futtatas(params IKapcsolatProba[] probak) => new(probak, _ido, _zona);

    private sealed class KamuProba(KapcsolattesztLepes lepes, ProbaEredmeny eredmeny, List<KapcsolattesztLepes>? sorrend = null) : IKapcsolatProba
    {
        public KapcsolattesztLepes Lepes => lepes;

        public Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken)
        {
            sorrend?.Add(lepes);
            return Task.FromResult(eredmeny);
        }
    }

    // Nem válaszoló szolgáltatás: csak a megszakítás állítja meg.
    private sealed class LogoProba(KapcsolattesztLepes lepes) : IKapcsolatProba
    {
        public KapcsolattesztLepes Lepes => lepes;

        public async Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            return ProbaEredmeny.Ok("soha");
        }
    }

    private sealed class KamuRepo(IsmertDokumentum? dokumentum) : IKapcsolattesztRepository
    {
        public Task<IsmertDokumentum?> UtolsoDokumentumAsync(CancellationToken cancellationToken) => Task.FromResult(dokumentum);

        public Task<bool> EredmenytMentAsync(string peldany, string json, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }

    private sealed class KamuDwh(StatuszValasz valasz) : IDwhStatusz
    {
        public List<string> DocumentIdk { get; } = [];

        public Task<StatuszValasz> StatuszAsync(string documentId, CancellationToken cancellationToken)
        {
            DocumentIdk.Add(documentId);
            return Task.FromResult(valasz);
        }

        public Task<HibanaploValasz> HibanaploAsync(string documentId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
    }
}

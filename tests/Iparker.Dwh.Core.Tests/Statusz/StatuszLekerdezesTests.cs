using System.Text;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Statusz;
using Microsoft.Extensions.Time.Testing;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Statusz;

/// <summary>
/// A függő küldések státuszlekérdezése (FR-03, FR-04, BR-51, BR-60c, BR-62) fake státuszsorozatokkal: állapotváltás az
/// állapotgépen át, hibanapló, újrapróbálás.
/// </summary>
public sealed class StatuszLekerdezesTests
{
    private const int FeladatId = 88;

    private static readonly DateTimeOffset _most = new(2027, 1, 1, 19, 0, 0, TimeSpan.Zero);
    private static readonly KuldesiIdoszak _idoszak = new(new DateOnly(2026, 12, 30), new DateOnly(2026, 12, 31));
    private static readonly int _szallas = AdatkorLeirok.Szallas.AdatkorId;
    private static readonly int _uzlet = AdatkorLeirok.Uzlet.AdatkorId;

    private readonly KamuKuldesek _kuldesek = new();
    private readonly KamuDwh _dwh = new();
    private readonly KamuHibanaplok _hibanaplok = new();
    private readonly KamuHibaNaplo _hibaNaplo = new();
    private readonly KamuEgyeztetes _egyeztetes = new();
    private readonly FakeTimeProvider _ido = new(_most);

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Theory]
    [InlineData(Feltoltve, "50: Sikeres adatátadás", Sikeres)]
    [InlineData(Feldolgozas, "50", Sikeres)]
    [InlineData(Feltoltve, "6", Figyelmeztetes)]
    [InlineData(Feldolgozas, "6: figyelmeztetéssel", Figyelmeztetes)]
    public async Task FR03_sikeres_DWH_statusz_lezarja_a_kuldest_hibanaplo_nelkul(int regi, string szoveg, int vart)
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott(szoveg));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, regi), FeladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.Lezarult, regi, vart), (eredmeny.Kimenet, eredmeny.RegiStatusz, eredmeny.UjStatusz));
        Assert.True(eredmeny.Rendben);
        var valtas = Assert.Single(_kuldesek.Valtasok);
        Assert.Equal((10, regi, vart, ValtasForrasa.StatuszLekerdezes, FeladatId), (valtas.KuldesLogId, valtas.RegiStatusz, valtas.UjStatusz, valtas.Forras, valtas.KuldesFeladatId!.Value));
        Assert.Equal("DWH-státusz: " + szoveg, valtas.Uzenet);
        Assert.Equal(_most, valtas.Idopont);
        Assert.Equal(0, _dwh.HibanaploHivasok);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task FR03_a_DWH_statuszlekerdezes_a_documentIdval_megy()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("0"));

        await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve, "DOC-123"), FeladatId, Ct);

        Assert.Equal(["DOC-123"], _dwh.StatuszDocumentIdk);
    }

    [Fact]
    public async Task BR53_3_bol_0_valtas_a_kuldes_fuggo_marad()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("0: feldolgozás alatt"));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.Fuggo, Feldolgozas), (eredmeny.Kimenet, eredmeny.UjStatusz));
        Assert.True(eredmeny.Rendben);
        Assert.Equal((Feltoltve, Feldolgozas), (Assert.Single(_kuldesek.Valtasok).RegiStatusz, _kuldesek.Valtasok[0].UjStatusz));
    }

    [Fact]
    public async Task BR53_ismetelt_0_nem_valtas_esemenyt_nem_ir()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("0"));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feldolgozas), FeladatId, Ct);

        Assert.Equal(StatuszLekerdezesKimenet.Fuggo, eredmeny.Kimenet);
        Assert.Empty(_kuldesek.Valtasok);
    }

    [Fact]
    public async Task FR04_hibas_statusznal_a_hibanaplo_a_DwhHibanaploba_es_az_ERRORS_ba_kerul()
    {
        const string Naplo = "szallas_20261231|20|hibás oszlopszám\nszallas_20261231|28|sorvégjel\n";
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("210: A csomag hibas"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Megjott("hiba_10.csv", Encoding.UTF8.GetBytes(Naplo)));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feldolgozas), FeladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.DwhHiba, CsomagHibas, HibanaploKimenet.Mentve), (eredmeny.Kimenet, eredmeny.UjStatusz, eredmeny.Hibanaplo));
        Assert.True(eredmeny.Rendben);
        Assert.Equal((Feldolgozas, CsomagHibas), (Assert.Single(_kuldesek.Valtasok).RegiStatusz, _kuldesek.Valtasok[0].UjStatusz));
        Assert.Equal((10, "hiba_10.csv", Naplo), Assert.Single(_hibanaplok.Mentesek));

        // A régi kliens formátuma: MSGDATA „DWH hibalog”, EXCEPTIONLIST „<fájlnév>: <tartalom>”.
        var hiba = Assert.Single(_hibaNaplo.Bejegyzesek);
        Assert.Equal((StatuszLekerdezes.HibanaploMsgData, "hiba_10.csv: " + Naplo, 10), (hiba.Uzenet, hiba.Kivetelek, hiba.KuldesLogId!.Value));

        // A napló tartalma nem kerül az eredmény üzenetébe (a feladat eredményébe és a naplóba, NFR-30).
        Assert.DoesNotContain("hibás oszlopszám", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("hiba_10.csv", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR63_a_csak_figyelmezteto_hibanaplo_most_nem_minosit_at_6_ra()
    {
        // A BR-63 átminősítése a T-1.11-ben (NY-03, NY-22): addig a DWH kódja marad.
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("22"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Megjott("h.csv", Encoding.UTF8.GetBytes("a,b,c,50\n")));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal(22, eredmeny.UjStatusz);
        Assert.Single(_kuldesek.Valtasok);
    }

    [Fact]
    public async Task BR60c_nincs_hibanaplo_eseten_a_210_marad_es_ERRORS_jelzi()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("210"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.NincsNaplo("Nem tartozik hiba log a dokumentumhoz."));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.DwhHiba, CsomagHibas, HibanaploKimenet.NincsNaplo), (eredmeny.Kimenet, eredmeny.UjStatusz, eredmeny.Hibanaplo));
        Assert.True(eredmeny.Rendben);
        Assert.Single(_kuldesek.Valtasok);
        Assert.Empty(_hibanaplok.Mentesek);
        Assert.Equal(1, _dwh.HibanaploHivasok);
        var hiba = Assert.Single(_hibaNaplo.Bejegyzesek);
        Assert.Contains("BR-60c", hiba.Kivetelek, StringComparison.Ordinal);
        Assert.Contains("DWH support", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR50a2_ismeretlen_statusz_999_a_nyers_szoveggel_es_a_hibanaplot_is_lekeri()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("Valami új válasz"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.NincsNaplo("Nem tartozik hiba log"));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feldolgozas), FeladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.DwhHiba, Ismeretlen), (eredmeny.Kimenet, eredmeny.UjStatusz));
        Assert.Equal("DWH-státusz: Valami új válasz", Assert.Single(_kuldesek.Valtasok).Uzenet);
        Assert.Equal(1, _dwh.HibanaploHivasok);
    }

    [Fact]
    public async Task BR62_atmeneti_hibara_ujraprobal_majd_a_valasz_szerint_valt()
    {
        _dwh.Statuszok.Enqueue(Hiba(HibaJelleg.HalozatiHiba));
        _dwh.Statuszok.Enqueue(Hiba(HibaJelleg.HttpStatusz, 503));
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("50"));

        var eredmeny = await IdoLeptetve(Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct));

        Assert.Equal(StatuszLekerdezesKimenet.Lezarult, eredmeny.Kimenet);
        Assert.Equal(3, _dwh.StatuszDocumentIdk.Count);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR62_kimerult_ujraproba_utan_az_allapot_nem_valtozik_es_ERRORS_sor_keszul()
    {
        for (var i = 0; i < 3; i++)
        {
            _dwh.Statuszok.Enqueue(Hiba(HibaJelleg.Idotullepes));
        }

        var eredmeny = await IdoLeptetve(Lekerdezes(maxProbalkozas: 3).LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct));

        Assert.Equal((StatuszLekerdezesKimenet.NemSikerult, Feltoltve, Feltoltve), (eredmeny.Kimenet, eredmeny.RegiStatusz, eredmeny.UjStatusz));
        Assert.False(eredmeny.Rendben);
        Assert.Equal(3, _dwh.StatuszDocumentIdk.Count);
        Assert.Empty(_kuldesek.Valtasok);
        var hiba = Assert.Single(_hibaNaplo.Bejegyzesek);
        Assert.Equal(10, hiba.KuldesLogId);
        Assert.Contains("3 kísérlet", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR60_nem_atmeneti_hibara_nincs_ujraproba()
    {
        _dwh.Statuszok.Enqueue(Hiba(HibaJelleg.Hitelesites));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal(StatuszLekerdezesKimenet.NemSikerult, eredmeny.Kimenet);
        Assert.Single(_dwh.StatuszDocumentIdk);
        Assert.Contains("1 kísérlet", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR61a_a_kiserlet_idokorlatja_idotullepeskent_ujraprobalhato()
    {
        _dwh.StatuszVarakozik = 1;
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("50"));

        var eredmeny = await IdoLeptetve(Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct));

        Assert.Equal(StatuszLekerdezesKimenet.Lezarult, eredmeny.Kimenet);
        Assert.Equal(2, _dwh.StatuszDocumentIdk.Count);
    }

    [Fact]
    public async Task FR04_a_hibanaplo_letoltesenek_hibaja_a_statuszt_nem_vonja_vissza()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("210"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.SoapUzletiFault, null, "ismeretlen fault")));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal((StatuszLekerdezesKimenet.DwhHiba, CsomagHibas, HibanaploKimenet.NemSikerult), (eredmeny.Kimenet, eredmeny.UjStatusz, eredmeny.Hibanaplo));
        Assert.False(eredmeny.Rendben);
        Assert.Single(_kuldesek.Valtasok);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task FR03_documentId_nelkuli_fuggo_kuldes_nem_kerdezheto()
    {
        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve, documentId: null), FeladatId, Ct);

        Assert.Equal(StatuszLekerdezesKimenet.NincsDokumentumAzonosito, eredmeny.Kimenet);
        Assert.False(eredmeny.Rendben);
        Assert.Empty(_dwh.StatuszDocumentIdk);
    }

    [Theory]
    [InlineData(Sikeres)]
    [InlineData(Csomagelokeszites)]
    [InlineData(Bizonytalan)]
    public async Task FR03_nem_fuggo_kuldes_statusza_nem_kerdezheto(int allapot)
    {
        await Assert.ThrowsAsync<ArgumentException>(() => Lekerdezes().LekerdezAsync(Fuggo(10, allapot), FeladatId, Ct));
    }

    [Fact]
    public async Task FR03_az_esti_lekerdezes_minden_fuggo_kuldest_sorban_lekerdez()
    {
        _kuldesek.Kuldesek.AddRange(
        [
            new FeladatKuldes(5, _szallas, _idoszak, Sikeres, "DOC-5"),
            new FeladatKuldes(12, _uzlet, _idoszak, Feldolgozas, "DOC-12"),
            new FeladatKuldes(11, _szallas, _idoszak, Feltoltve, "DOC-11"),
            new FeladatKuldes(13, _szallas, _idoszak, Bizonytalan),
        ]);
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("50"));
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("0"));

        var eredmenyek = await Lekerdezes().FuggoketAsync(null, FeladatId, Ct);

        Assert.Equal([11, 12], eredmenyek.Select(e => e.KuldesLogId));
        Assert.Equal(["DOC-11", "DOC-12"], _dwh.StatuszDocumentIdk);
        Assert.Equal([(AdatkorLeirok.Szallas.Kod, StatuszLekerdezesKimenet.Lezarult), (AdatkorLeirok.Uzlet.Kod, StatuszLekerdezesKimenet.Fuggo)], eredmenyek.Select(e => (e.AdatkorKod, e.Kimenet)));
        Assert.Null(_kuldesek.KertAdatkor);
    }

    [Fact]
    public async Task FR03_az_esti_lekerdezes_az_adatkorre_szurhet()
    {
        await Lekerdezes().FuggoketAsync(_uzlet, FeladatId, Ct);

        Assert.Equal(_uzlet, _kuldesek.KertAdatkor);
    }

    [Fact]
    public void FR03_fuggo_kuldes_nelkul_a_feladat_kesz_nincs_teendo()
    {
        var lezaras = StatuszLekerdezesEredmeny.Lezaras([]);

        Assert.True(lezaras.Sikeres);
        Assert.Equal(StatuszLekerdezesEredmeny.NincsFuggoUzenet, lezaras.Uzenet);
        Assert.Null(lezaras.KuldesLogId);
    }

    [Fact]
    public void FR03_a_feladat_hibas_ha_egy_lekerdezes_nem_sikerult_es_egy_kuldesnel_azonositja()
    {
        StatuszLekerdezesEredmeny rendben = new(11, "SZALLAS", "D", StatuszLekerdezesKimenet.Lezarult, Feltoltve, Sikeres, "DWH-státusz: 50");
        StatuszLekerdezesEredmeny hibas = new(12, "UZLET", "E", StatuszLekerdezesKimenet.NemSikerult, Feltoltve, Feltoltve, "sikertelen");

        var ketto = StatuszLekerdezesEredmeny.Lezaras([rendben, hibas]);
        var egy = StatuszLekerdezesEredmeny.Lezaras([rendben]);

        Assert.False(ketto.Sikeres);
        Assert.Null(ketto.KuldesLogId);
        Assert.Equal("SZALLAS KuldesLog 11: DWH-státusz: 50; UZLET KuldesLog 12: sikertelen", ketto.Uzenet);
        Assert.True(egy.Sikeres);
        Assert.Equal(11, egy.KuldesLogId);
    }

    [Fact]
    public void FR46_a_meg_fuggo_kuldes_rendben_levo_kimenet()
    {
        StatuszLekerdezesEredmeny fuggo = new(11, "SZALLAS", "D", StatuszLekerdezesKimenet.Fuggo, Feltoltve, Feldolgozas, "DWH-státusz: 0");

        Assert.True(StatuszLekerdezesEredmeny.Lezaras([fuggo]).Sikeres);
    }

    [Fact]
    public async Task FR08_BR58_203_as_statusznal_a_hibanaplo_alapjan_egyeztet_es_az_eredmeny_a_lekerdezesbe_kerul()
    {
        const string Naplo = "szallas|203|Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)\n";
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("203: Hibas ido intervallum"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Megjott("h.csv", Encoding.UTF8.GetBytes(Naplo)));
        _egyeztetes.Eredmeny = new EgyeztetesEredmeny(10, "szallas", EgyeztetesKimenet.Javitva, null, null, "Automatikus egyeztetés: javítva.");

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        var (kuldes, ujStatusz, szoveg, feladatId) = Assert.Single(_egyeztetes.Hivasok);
        Assert.Equal((10, HibasIdoIntervallum, FeladatId), (kuldes.KuldesLogId, ujStatusz, feladatId));
        Assert.Contains(Naplo, szoveg, StringComparison.Ordinal);
        Assert.Same(_egyeztetes.Eredmeny, eredmeny.Egyeztetes);
        Assert.EndsWith("Automatikus egyeztetés: javítva.", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("20261210", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR08_pontositas_0_25_a_210_es_statusz_is_egyeztetest_indit()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("210"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Megjott("h.csv", Encoding.UTF8.GetBytes("x|210|hiba\n")));

        await Lekerdezes().LekerdezAsync(Fuggo(10, Feldolgozas), FeladatId, Ct);

        Assert.Equal(CsomagHibas, Assert.Single(_egyeztetes.Hivasok).UjStatusz);
    }

    [Theory]
    [InlineData("22")]
    [InlineData("999")]
    [InlineData("29")]
    public async Task FR08_mas_hibakodnal_nincs_egyeztetes(string statusz)
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott(statusz));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.NincsNaplo("Nem tartozik hiba log."));

        var eredmeny = await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Empty(_egyeztetes.Hivasok);
        Assert.Null(eredmeny.Egyeztetes);
    }

    [Fact]
    public async Task BR58_hibanaplo_nelkul_a_statuszszoveg_alapjan_egyeztet()
    {
        const string Statusz = "203: Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)";
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott(Statusz));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.Egyeb, null, "hiba")));

        await Lekerdezes(maxProbalkozas: 1).LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal(Statusz, Assert.Single(_egyeztetes.Hivasok).Szoveg);
    }

    [Fact]
    public async Task BR58_ha_a_hibanaplo_nem_jott_le_es_a_statuszszovegben_sincs_intervallum_nincs_egyeztetes()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("203"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.Sikertelen(new DwhHivasHiba(HibaJelleg.Egyeb, null, "hiba")));

        var eredmeny = await Lekerdezes(maxProbalkozas: 1).LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Empty(_egyeztetes.Hivasok);
        Assert.Equal(HibanaploKimenet.NemSikerult, eredmeny.Hibanaplo);
    }

    [Fact]
    public async Task BR58_nincs_hibanaplo_eseten_a_statuszszoveggel_egyeztet()
    {
        _dwh.Statuszok.Enqueue(new StatuszValasz.Megjott("203"));
        _dwh.Hibanaplok.Enqueue(new HibanaploValasz.NincsNaplo("Nem tartozik hiba log."));

        await Lekerdezes().LekerdezAsync(Fuggo(10, Feltoltve), FeladatId, Ct);

        Assert.Equal("203", Assert.Single(_egyeztetes.Hivasok).Szoveg);
    }

    private static StatuszValasz.Sikertelen Hiba(HibaJelleg jelleg, int? http = null) =>
        new StatuszValasz.Sikertelen(new DwhHivasHiba(jelleg, http, jelleg.ToString()));

    private static FeladatKuldes Fuggo(int id, int allapot, string? documentId = "DOC-1") =>
        new(id, _szallas, _idoszak, allapot, documentId);

    // A várakozás és az időkorlát a FakeTimeProvider-en: léptetés, amíg a lekérdezés be nem fejeződik.
    private async Task<T> IdoLeptetve<T>(Task<T> feladat)
    {
        for (var i = 0; i < 10_000 && !feladat.IsCompleted; i++)
        {
            _ido.Advance(TimeSpan.FromSeconds(1));
            await Task.Yield();
        }

        return await feladat;
    }

    private StatuszLekerdezes Lekerdezes(int maxProbalkozas = 5) => new(
        _kuldesek,
        _dwh,
        _hibanaplok,
        _hibaNaplo,
        new FeltoltesUjraprobalas(maxProbalkozas, TimeSpan.FromSeconds(30)),
        _egyeztetes,
        _ido);

    private sealed class KamuEgyeztetes : IAutomatikusEgyeztetes
    {
        public List<(FeladatKuldes Kuldes, int UjStatusz, string Szoveg, int KuldesFeladatId)> Hivasok { get; } = [];

        public EgyeztetesEredmeny? Eredmeny { get; set; }

        public Task<EgyeztetesEredmeny?> HibanaplobolAsync(FeladatKuldes kuldes, int ujStatusz, string hibanaplo, int kuldesFeladatId, CancellationToken cancellationToken)
        {
            Hivasok.Add((kuldes, ujStatusz, hibanaplo, kuldesFeladatId));
            return Task.FromResult(Eredmeny);
        }
    }

    private sealed class KamuKuldesek : IKuldesLogRepository
    {
        public List<FeladatKuldes> Kuldesek { get; } = [];

        public List<AllapotValtas> Valtasok { get; } = [];

        public int? KertAdatkor { get; private set; } = -1;

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken)
        {
            KertAdatkor = adatkorId;
            return Task.FromResult<IReadOnlyList<FeladatKuldes>>([.. Kuldesek.Where(k => adatkorId is null || k.AdatkorId == adatkorId)]);
        }

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
        {
            // Mint a valós repó: csak az állapotgép által megengedett váltás (BR-52, BR-53).
            Assert.True(AllapotGep.Megengedett(valtas.RegiStatusz, valtas.UjStatusz, valtas.Forras), $"{valtas.RegiStatusz} → {valtas.UjStatusz}");
            Assert.Null(mezok);
            Valtasok.Add(valtas);
            return Task.CompletedTask;
        }

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuDwh : IDwhStatusz
    {
        public Queue<StatuszValasz> Statuszok { get; } = new();

        public Queue<HibanaploValasz> Hibanaplok { get; } = new();

        public List<string> StatuszDocumentIdk { get; } = [];

        public int HibanaploHivasok { get; private set; }

        // Ennyi hívás a megszakításig (az időkorlátig) vár.
        public int StatuszVarakozik { get; set; }

        public async Task<StatuszValasz> StatuszAsync(string documentId, CancellationToken cancellationToken)
        {
            StatuszDocumentIdk.Add(documentId);
            if (StatuszVarakozik > 0)
            {
                StatuszVarakozik--;
                await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            }

            return Statuszok.Dequeue();
        }

        public Task<HibanaploValasz> HibanaploAsync(string documentId, CancellationToken cancellationToken)
        {
            HibanaploHivasok++;
            return Task.FromResult(Hibanaplok.Dequeue());
        }
    }

    private sealed class KamuHibanaplok : IDwhHibanaploRepository
    {
        public List<(int KuldesLogId, string Fajlnev, string Tartalom)> Mentesek { get; } = [];

        public Task MentAsync(int kuldesLogId, string fajlnev, string tartalom, CancellationToken cancellationToken)
        {
            Mentesek.Add((kuldesLogId, fajlnev, tartalom));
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

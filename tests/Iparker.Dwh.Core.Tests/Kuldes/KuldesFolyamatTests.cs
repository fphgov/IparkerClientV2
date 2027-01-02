using System.Text;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Csomag;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Lanc;
using Iparker.Dwh.Core.Levalogatas;
using Iparker.Dwh.Core.Statusz;
using Iparker.Dwh.Core.Tests.Eloellenorzes;
using Iparker.Dwh.Core.Tests.Idoszak;
using Microsoft.Extensions.Time.Testing;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Kuldes;

/// <summary>A küldési folyamat (SPEC 9.4/3) kamu függőségekkel: időszak, lánc, csomag, állapotok és hibák.</summary>
public sealed class KuldesFolyamatTests
{
    private const int FeladatId = 77;
    private const int UjKuldesId = 500;
    private const string ElozoChecksum = "0123456789abcdef0123456789abcdef";

    // 2027-01-01 01:30 UTC = 02:30 Budapest; a tegnap 2026-12-31.
    private static readonly DateTimeOffset _most = new(2027, 1, 1, 1, 30, 0, TimeSpan.Zero);
    private static readonly TimeZoneInfo _zona = TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");
    private static readonly KuldesiIdoszak _idoszak = new(new DateOnly(2026, 12, 29), new DateOnly(2026, 12, 31));
    private static readonly AdatkorLeiro _szallas = AdatkorLeirok.Szallas;

    private readonly KamuKuldesek _kuldesek = new();
    private readonly KamuLevalogato _levalogato = new();
    private readonly KamuDeperson _deperson = new();
    private readonly KamuTarGz _tarGz = new();
    private readonly KamuCsomagtar _csomagtar = new();
    private readonly KamuFeltolto _feltolto = new();
    private readonly KamuHibaNaplo _hibaNaplo = new();
    private readonly KamuStatusz _statusz;

    public KuldesFolyamatTests()
    {
        _statusz = new KamuStatusz(_kuldesek);
    }

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    private static AllomanyLeiro DeperszonalizalandoAllomany => _szallas.Allomanyok.First(a => a.Deperszonalizalando);

    private static AllomanyLeiro NemDeperszonalizalandoAllomany => _szallas.Allomanyok.First(a => !a.Deperszonalizalando);

    [Fact]
    public async Task BR10_naprakesz_lancnal_nincs_teendo_es_kuldes_sem_jon_letre()
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 31)));

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Naprakesz, eredmeny.Kimenet);
        Assert.True(eredmeny.Rendben);
        Assert.Null(_kuldesek.Letrehozott);
        Assert.Equal(_szallas.AdatkorId, _kuldesek.KertAdatkor);
    }

    [Theory]
    [InlineData(Feltoltve)]
    [InlineData(Feldolgozas)]
    [InlineData(Csomagelokeszites)]
    public async Task BR51_fuggo_kuldes_mellett_a_napi_kuldes_kihagyja_az_adatkort(int fuggo)
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, fuggo));

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.FuggoMiattKihagyva, eredmeny.Kimenet);
        Assert.True(eredmeny.Rendben);
        Assert.Null(_kuldesek.Letrehozott);
    }

    [Theory]
    [InlineData(Feltoltve)]
    [InlineData(Feldolgozas)]
    public async Task BR51_fuggo_kuldesnel_a_napi_kuldes_egyszer_lekerdezi_a_statuszt(int fuggo)
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, fuggo, "DOC-9"));

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal([2], _statusz.Lekerdezettek);
        Assert.Equal(AdatkorKuldesKimenet.FuggoMiattKihagyva, eredmeny.Kimenet);
        Assert.Equal(2, Assert.Single(eredmeny.Statuszok!).KuldesLogId);
    }

    [Fact]
    public async Task BR51_helyi_1_es_kuldes_mellett_nincs_statuszlekerdezes()
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, Feltoltve, "DOC-9"));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(3, _szallas.AdatkorId, _idoszak, Csomagelokeszites));

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Empty(_statusz.Lekerdezettek);
        Assert.Null(eredmeny.Statuszok);
        Assert.Equal(AdatkorKuldesKimenet.FuggoMiattKihagyva, eredmeny.Kimenet);
    }

    [Fact]
    public async Task BR51_ha_a_fuggo_kuldes_sikeresen_lezarult_a_lanc_naprakesz()
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, Feltoltve, "DOC-9"));
        _statusz.UjAllapot[2] = FolyamatStatusz.Sikeres;

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Naprakesz, eredmeny.Kimenet);
        Assert.Equal(StatuszLekerdezesKimenet.Lezarult, Assert.Single(eredmeny.Statuszok!).Kimenet);
        Assert.Null(_kuldesek.Letrehozott);
    }

    [Fact]
    public async Task BR51_BR12_ha_a_DWH_hibat_jelzett_a_napi_kuldes_a_hibas_idoszakot_ujra_kuldi()
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, Feldolgozas, "DOC-9"));
        _statusz.UjAllapot[2] = CsomagHibas;

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.Equal(_idoszak, _kuldesek.Letrehozott!.Idoszak);
        Assert.Equal(StatuszLekerdezesKimenet.DwhHiba, Assert.Single(eredmeny.Statuszok!).Kimenet);
    }

    [Fact]
    public async Task BR13_sikeres_kuldes_nelkul_a_napi_kuldes_blokkolt()
    {
        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Blokkolt, eredmeny.Kimenet);
        Assert.False(eredmeny.Rendben);
        Assert.Equal([FeladatHibaOka.NincsSikeresKuldes], eredmeny.Okok);
        Assert.Null(_kuldesek.Letrehozott);
    }

    [Fact]
    public async Task BR57_bizonytalan_kuldes_utan_a_napi_kuldes_blokkolt()
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, Bizonytalan));

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Blokkolt, eredmeny.Kimenet);
        Assert.Contains(FeladatHibaOka.BizonytalanKuldes, eredmeny.Okok!);
        Assert.Null(_kuldesek.Letrehozott);
    }

    [Fact]
    public async Task BR10_a_napi_kuldes_az_utolso_sikeres_utani_naptol_tegnapig_kuld()
    {
        _kuldesek.FeladatKuldesek.Add(Sikeres(1, new DateOnly(2026, 12, 28)));
        _kuldesek.FeladatKuldesek.Add(new FeladatKuldes(2, _szallas.AdatkorId, _idoszak, SikertelenFeltoltes));

        var eredmeny = await Folyamat().NapiAsync(_szallas, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.Equal(_idoszak, _kuldesek.Letrehozott!.Idoszak);
    }

    [Fact]
    public async Task BR21_BR22_ures_csomag_tar_gz_checksum_es_deperson_nelkul_megy_a_lanc_nem_lep()
    {
        _kuldesek.UtolsoSikeres = SikeresLog(ElozoChecksum);

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.True(eredmeny.Ures);
        Assert.Empty(_deperson.Hivasok);
        Assert.Empty(_tarGz.Hivasok);
        Assert.Empty(_csomagtar.Mentesek);

        var (metaadat, tartalom) = Assert.Single(_feltolto.Hivasok);
        Assert.Null(tartalom);
        Assert.True(metaadat.Ures);
        Assert.Null(metaadat.Checksum);

        // BR-22: a KuldesLog.Checksum az előző sikeres küldésé.
        var elso = _kuldesek.Valtasok[0];
        Assert.Equal((Csomagelokeszites, KuldesInditasa), (elso.Valtas.RegiStatusz, elso.Valtas.UjStatusz));
        Assert.Equal(ElozoChecksum, elso.Mezok!.Checksum);
        Assert.True(elso.Mezok.Ures);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, Feltoltve], _kuldesek.Allapotok);
    }

    [Fact]
    public async Task BR30_BR32_nem_ures_csomag_checksumja_az_elozo_sikeresre_epul_es_a_csomag_a_csomagtarba_kerul()
    {
        _kuldesek.UtolsoSikeres = SikeresLog(ElozoChecksum);
        _levalogato.Sorok[NemDeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(NemDeperszonalizalandoAllomany, 0)];

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.False(eredmeny.Ures);
        var tar = Assert.Single(_tarGz.Eredmenyek);
        var vart = ChecksumLanc.Szamol(ElozoChecksum, tar);

        var (metaadat, tartalom) = Assert.Single(_feltolto.Hivasok);
        Assert.Equal(vart, metaadat.Checksum);
        Assert.False(metaadat.Ures);
        Assert.Equal(tar, tartalom!.Value.ToArray());
        Assert.Equal(vart, _kuldesek.Valtasok[0].Mezok!.Checksum);

        var mentes = Assert.Single(_csomagtar.Mentesek);
        Assert.Equal((UjKuldesId, FeladatId, eredmeny.Csomagnev!), (mentes.KuldesLogId!.Value, mentes.FeladatId, mentes.Fajlnev));
        Assert.Equal(tar, mentes.Tartalom);
    }

    [Fact]
    public async Task BR31_elozo_checksum_nelkul_a_lanckezdo_az_elotag()
    {
        _levalogato.Sorok[NemDeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(NemDeperszonalizalandoAllomany, 0)];

        await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        var tar = Assert.Single(_tarGz.Eredmenyek);
        Assert.Equal(ChecksumLanc.Szamol(ChecksumLanc.LancKezdo, tar), Assert.Single(_feltolto.Hivasok).Metaadat.Checksum);
    }

    [Fact]
    public async Task BR09_a_csomag_minden_dat_allomanyt_es_egy_naplot_tartalmaz_nev_szerint_rendezve_BOM_nelkul()
    {
        _levalogato.Sorok[NemDeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(NemDeperszonalizalandoAllomany, 0)];

        await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        var allomanyok = Assert.Single(_tarGz.Hivasok);
        Assert.Equal(_szallas.Allomanyok.Count + 1, allomanyok.Count);
        Assert.Equal(allomanyok.Select(a => a.Nev).Order(StringComparer.Ordinal), allomanyok.Select(a => a.Nev));
        Assert.Single(allomanyok, a => a.Nev.EndsWith(".log", StringComparison.Ordinal));
        Assert.All(allomanyok, a => Assert.False(a.Tartalom.Span.StartsWith(new byte[] { 0xEF, 0xBB, 0xBF })));
    }

    [Fact]
    public async Task BR14_a_sorszam_a_korabbi_azonos_ideju_kuldesek_utan_kovetkezik_a_csomagnev_utotagot_kap()
    {
        _kuldesek.KorabbiSorszamok.AddRange([0, 1]);
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(2, _kuldesek.Letrehozott!.KuldesSorszama);
        Assert.Equal("iparker_szallas_735638_735638_20261229_20261231_2.tar.gz", eredmeny.Csomagnev);
        Assert.Equal(eredmeny.Csomagnev, _kuldesek.Letrehozott.Fajlnev);
        Assert.Equal(_kuldesek.Letrehozott.FeladasAzonosito, eredmeny.FeladasAzonosito);

        // A régi kliens fileName paramétere: a csomagnév kiterjesztés nélkül, az utótaggal.
        Assert.Equal("iparker_szallas_735638_735638_20261229_20261231_2", Assert.Single(_deperson.Hivasok).CsomagMappa);
    }

    [Fact]
    public async Task BR50_csak_a_deperszonalizalando_adatsoros_allomany_megy_a_Depersonhoz_es_a_valasza_kerul_a_csomagba()
    {
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];
        _levalogato.Sorok[NemDeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(NemDeperszonalizalandoAllomany, 0)];
        _deperson.Atalakitas = t => t.Replace("szoveg 0", "hash0", StringComparison.Ordinal);

        await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        var hivas = Assert.Single(_deperson.Hivasok);
        Assert.Same(DeperszonalizalandoAllomany, hivas.Allomany);
        Assert.Equal(new DateOnly(2027, 1, 1), hivas.FutasNapja);

        var dat = Assert.Single(_tarGz.Hivasok.Single(), a => a.Nev.Contains("_" + DeperszonalizalandoAllomany.Nev + "_", StringComparison.Ordinal));
        var szoveg = Encoding.UTF8.GetString(dat.Tartalom.Span);
        Assert.Contains("hash0", szoveg, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR53d_Deperson_hiba_eseten_60_ERRORS_sor_es_nincs_feltoltes()
    {
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];
        _deperson.Hiba = new DepersonHibaException(DepersonHibaOka.ErrorCode, "szhely", "A Deperson hibát jelzett (ErrorCode 2202).", 400, "2202");

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.Contains("2202", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Equal([Csomagelokeszites, SikertelenFeltoltes], _kuldesek.Allapotok);
        Assert.Empty(_feltolto.Hivasok);
        Assert.Empty(_csomagtar.Mentesek);
        var hiba = Assert.Single(_hibaNaplo.Bejegyzesek);
        Assert.Equal(UjKuldesId, hiba.KuldesLogId);
        Assert.Contains(nameof(DepersonHibaException), hiba.Kivetelek, StringComparison.Ordinal);
        Assert.Same(_deperson.Hiba, eredmeny.Kivetel);
    }

    [Fact]
    public async Task BR55_varatlan_hiba_az_elokeszitesben_60_lesz_az_uzenet_csak_a_tipust_tartalmazza()
    {
        _levalogato.Hiba = new InvalidOperationException("titkos részlet");

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.Contains(nameof(InvalidOperationException), eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("titkos", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("titkos", _kuldesek.Valtasok[^1].Valtas.EsemenyUzenet, StringComparison.Ordinal);
        Assert.Equal([Csomagelokeszites, SikertelenFeltoltes], _kuldesek.Allapotok);
        Assert.Contains("titkos", Assert.Single(_hibaNaplo.Bejegyzesek).Kivetelek, StringComparison.Ordinal);
    }

    [Fact]
    public async Task FR07_eloellenorzesi_hiba_eseten_60_a_DWH_koddal_az_uzenetben_es_nincs_feltoltes()
    {
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];

        // A Deperson egy plusz mezőt ad vissza: 20-as (oszlopszerkezet) hiba.
        _deperson.Atalakitas = t => t + "|tobblet";

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.Contains("DWH 20", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Equal([Csomagelokeszites, SikertelenFeltoltes], _kuldesek.Allapotok);
        Assert.Empty(_tarGz.Hivasok);
        Assert.Empty(_csomagtar.Mentesek);
        Assert.Empty(_feltolto.Hivasok);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR60a_a_DWH_elutasitasa_60()
    {
        _feltolto.Eredmeny = new FeltoltesEredmeny.Elutasitva("Hibás fájl név");

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.Contains("Hibás fájl név", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, SikertelenFeltoltes], _kuldesek.Allapotok);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR60a_metaadat_fault_eseten_60_es_a_fault_szovege_az_esemenybe_es_az_ERRORS_ba_kerul()
    {
        const string Fault = "A fájlnév és a metadatok nem egyeznek (időszaktól)";
        _feltolto.Eredmeny = new FeltoltesEredmeny.Elutasitva(Fault);

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.Contains(Fault, _kuldesek.Valtasok[^1].Valtas.EsemenyUzenet, StringComparison.Ordinal);
        Assert.Contains(Fault, Assert.Single(_hibaNaplo.Bejegyzesek).Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR60b_valasz_nelkuli_kiserlet_utani_mar_letezik_901_admin_dontessel()
    {
        _feltolto.Eredmeny = new FeltoltesEredmeny.MarLetezik("2 kísérlet, ebből 1 válasz nélkül; az utolsó: A csomag már létezik.", ElozoKiserletValaszNelkul: true);

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.MarLetezik, eredmeny.Kimenet);
        Assert.False(eredmeny.Rendben);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, Megszakadt], _kuldesek.Allapotok);
        Assert.Contains("admin döntés", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Contains("A csomag már létezik.", Assert.Single(_hibaNaplo.Bejegyzesek).Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR60b_BR14_elso_valaszra_mar_letezik_60_csomagnev_utkozes()
    {
        _feltolto.Eredmeny = new FeltoltesEredmeny.MarLetezik("1 kísérlet, ebből 0 válasz nélkül; az utolsó: A csomag már létezik.", ElozoKiserletValaszNelkul: false);

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.CsomagnevUtkozes, eredmeny.Kimenet);
        Assert.False(eredmeny.Rendben);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, SikertelenFeltoltes], _kuldesek.Allapotok);
        Assert.Contains("BR-14", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR61_a_szerverig_el_nem_jutott_feltoltes_60()
    {
        _feltolto.Eredmeny = new FeltoltesEredmeny.NemJutottEl("DNS");

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, SikertelenFeltoltes], _kuldesek.Allapotok);
    }

    [Fact]
    public async Task BR57_valasz_nelkul_maradt_feltoltes_903_nem_60()
    {
        _feltolto.Eredmeny = new FeltoltesEredmeny.Bizonytalan("időtúllépés");

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Bizonytalan, eredmeny.Kimenet);
        Assert.False(eredmeny.Rendben);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, Bizonytalan], _kuldesek.Allapotok);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR57_BR61_ujraprobalt_idotullepes_utan_a_kuldes_903_nem_60()
    {
        var ido = new FakeTimeProvider(_most);
        var kiserlet = new IdotullepoKiserlet();
        var feltolto = new UjraprobaloFeltolto(kiserlet, new FeltoltesUjraprobalas(3, TimeSpan.FromSeconds(300)), ido);

        var feladat = Folyamat(feltolto).KuldAsync(_szallas, _idoszak, FeladatId, Ct);
        for (var i = 0; i < 10_000 && !feladat.IsCompleted; i++)
        {
            ido.Advance(TimeSpan.FromSeconds(1));
            await Task.Yield();
        }

        var eredmeny = await feladat;

        Assert.Equal(AdatkorKuldesKimenet.Bizonytalan, eredmeny.Kimenet);
        Assert.Equal(3, kiserlet.Hivasok);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, Bizonytalan], _kuldesek.Allapotok);
        Assert.Contains("3 kísérlet, ebből 3 válasz nélkül", eredmeny.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR55_a_feltolto_varatlan_kivetele_901()
    {
        _feltolto.Hiba = new InvalidOperationException("programhiba");

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Megszakadt, eredmeny.Kimenet);
        Assert.Equal([Csomagelokeszites, KuldesInditasa, Megszakadt], _kuldesek.Allapotok);
        Assert.Same(_feltolto.Hiba, eredmeny.Kivetel);
        Assert.Single(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task Feltoltes_utan_3_a_documentId_es_a_varakozasi_ido_a_KuldesLogba_kerul()
    {
        _feltolto.Eredmeny = new FeltoltesEredmeny.Atvett("DOC-42", 3600);

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal("DOC-42", eredmeny.DocumentId);
        var utolso = _kuldesek.Valtasok[^1];
        Assert.Equal(Feltoltve, utolso.Valtas.UjStatusz);
        Assert.Equal(("DOC-42", 3600), (utolso.Mezok!.UzenetAzonosito, utolso.Mezok.VarakozasiIdo));
        Assert.All(_kuldesek.Valtasok, v => Assert.Equal((ValtasForrasa.Kuldes, FeladatId), (v.Valtas.Forras, v.Valtas.KuldesFeladatId!.Value)));
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task A_metaadat_a_7_1_szerint_helyi_feladasi_idovel_es_a_KuldesLog_feladasi_azonositojaval()
    {
        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        var metaadat = Assert.Single(_feltolto.Hivasok).Metaadat;
        Assert.Equal(eredmeny.Csomagnev, metaadat.FajlNev);
        Assert.Equal("SZALLAS", metaadat.AdatkorAzon);
        Assert.Equal(("735638", "735638", "1.0", "1.0.622.0"), (metaadat.PirCode, metaadat.Felado, metaadat.FajlVerzio, metaadat.DeperszonVerzio));
        Assert.Equal(_kuldesek.Letrehozott!.FeladasAzonosito, metaadat.FeladasAzonosito);
        Assert.Equal(new DateTime(2027, 1, 1, 2, 30, 0), metaadat.FeladasIdopontja);
        Assert.Equal(metaadat.FeladasIdopontja, metaadat.LevalogatasIdopontja);
        Assert.Equal((_idoszak.Tol, _idoszak.Ig), (metaadat.IdoszakTol, metaadat.IdoszakIg));
        Assert.Equal(_most, _kuldesek.Valtasok[0].Mezok!.FeladasIdopontja);
    }

    [Fact]
    public async Task BR15_a_mai_napot_tartalmazo_idoszak_nem_kuldheto()
    {
        var ma = new KuldesiIdoszak(new DateOnly(2026, 12, 29), new DateOnly(2027, 1, 1));

        await Assert.ThrowsAsync<ArgumentException>(() => Folyamat().KuldAsync(_szallas, ma, FeladatId, Ct));

        Assert.Null(_kuldesek.Letrehozott);
    }

    [Fact]
    public async Task BR55_leallitaskor_a_kuldes_1_es_allapotban_marad_az_indulasi_ellenorzesnek()
    {
        using var cts = new CancellationTokenSource();
        _levalogato.Muvelet = () => cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, cts.Token));

        Assert.NotNull(_kuldesek.Letrehozott);
        Assert.Empty(_kuldesek.Valtasok);
        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    [Fact]
    public async Task BR33_lanc_ujrainditas_checksumja_a_lanckezdore_epul_nem_az_elozore()
    {
        _kuldesek.UtolsoSikeres = SikeresLog(ElozoChecksum);
        _levalogato.Sorok[NemDeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(NemDeperszonalizalandoAllomany, 0)];

        var eredmeny = await Folyamat().LancUjrainditasAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.Contains("lánc-újraindítással", eredmeny.Uzenet, StringComparison.Ordinal);
        var tar = Assert.Single(_tarGz.Eredmenyek);
        var vart = ChecksumLanc.Szamol(ChecksumLanc.LancKezdo, tar);
        Assert.Equal(vart, Assert.Single(_feltolto.Hivasok).Metaadat.Checksum);
        Assert.Equal(vart, _kuldesek.Valtasok[0].Mezok!.Checksum);
        Assert.Contains("BR-33", _kuldesek.Valtasok[0].Valtas.EsemenyUzenet, StringComparison.Ordinal);
        Assert.Equal(UjKuldesId, Assert.Single(_csomagtar.Mentesek).KuldesLogId);
    }

    [Fact]
    public async Task BR22_FR14_ures_csomagnal_a_lanc_ujrainditas_nem_hat_a_checksum_az_elozo()
    {
        _kuldesek.UtolsoSikeres = SikeresLog(ElozoChecksum);

        var eredmeny = await Folyamat().LancUjrainditasAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(AdatkorKuldesKimenet.Feltoltve, eredmeny.Kimenet);
        Assert.True(eredmeny.Rendben);
        Assert.Contains("nem hatott", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Null(Assert.Single(_feltolto.Hivasok).Metaadat.Checksum);
        Assert.Equal(ElozoChecksum, _kuldesek.Valtasok[0].Mezok!.Checksum);
        Assert.Contains("nem hat", _kuldesek.Valtasok[0].Valtas.EsemenyUzenet, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR40_BR41_ujrakuldes_sorszama_plusz_egy_a_csomagnev_utotagot_kap_a_checksum_az_utolso_sikeresre_epul()
    {
        // Az ismételt küldés alapja a 0-s sorszámú sikeres küldés; a teljes csomag megy újra (BR-40).
        _kuldesek.UtolsoSikeres = SikeresLog(ElozoChecksum);
        _kuldesek.KorabbiSorszamok.Add(0);
        _levalogato.Sorok[NemDeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(NemDeperszonalizalandoAllomany, 0)];

        var eredmeny = await Folyamat().KuldAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(1, _kuldesek.Letrehozott!.KuldesSorszama);
        Assert.Equal("iparker_szallas_735638_735638_20261229_20261231_1.tar.gz", eredmeny.Csomagnev);
        var allomanyok = Assert.Single(_tarGz.Hivasok);
        Assert.Equal(_szallas.Allomanyok.Count + 1, allomanyok.Count);
        Assert.All(allomanyok, a => Assert.DoesNotContain("_1.", a.Nev, StringComparison.Ordinal));
        Assert.Equal(ChecksumLanc.Szamol(ElozoChecksum, Assert.Single(_tarGz.Eredmenyek)), Assert.Single(_feltolto.Hivasok).Metaadat.Checksum);
    }

    [Fact]
    public async Task FR12_dry_run_nem_hoz_letre_kuldest_nem_tolt_fel_es_a_csomagot_kuldes_nelkul_menti()
    {
        _kuldesek.UtolsoSikeres = SikeresLog(ElozoChecksum);
        _kuldesek.KorabbiSorszamok.Add(0);
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];

        var eredmeny = await Folyamat().DryRunAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(DryRunKimenet.Kesz, eredmeny.Kimenet);
        Assert.True(eredmeny.Lezaras.Sikeres);
        Assert.Null(eredmeny.Lezaras.KuldesLogId);
        Assert.Equal("iparker_szallas_735638_735638_20261229_20261231_1.tar.gz", eredmeny.Csomagnev);
        Assert.Null(_kuldesek.Letrehozott);
        Assert.Empty(_kuldesek.Valtasok);
        Assert.Empty(_feltolto.Hivasok);
        Assert.Empty(_hibaNaplo.Bejegyzesek);

        // Deperszonalizálás igen (FR-12), a csomag a csomagtárba KuldesLogId nélkül.
        Assert.Single(_deperson.Hivasok);
        var mentes = Assert.Single(_csomagtar.Mentesek);
        Assert.Equal((null, FeladatId, eredmeny.Csomagnev), (mentes.KuldesLogId, mentes.FeladatId, mentes.Fajlnev));
        Assert.Equal(Assert.Single(_tarGz.Eredmenyek), mentes.Tartalom);
        Assert.Equal(mentes.Tartalom.Length, eredmeny.Meret);
    }

    [Fact]
    public async Task FR12_BR21_ures_dry_run_kesz_csomag_nelkul()
    {
        var eredmeny = await Folyamat().DryRunAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(DryRunKimenet.Ures, eredmeny.Kimenet);
        Assert.True(eredmeny.Ures);
        Assert.True(eredmeny.Lezaras.Sikeres);
        Assert.Empty(_tarGz.Hivasok);
        Assert.Empty(_csomagtar.Mentesek);
        Assert.Null(_kuldesek.Letrehozott);
    }

    [Fact]
    public async Task FR12_FR07_dry_run_eloellenorzesi_hibanal_a_csomag_mentve_a_feladat_hibas()
    {
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];
        _deperson.Atalakitas = t => t + "|tobblet";

        var eredmeny = await Folyamat().DryRunAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(DryRunKimenet.EloellenorzesHiba, eredmeny.Kimenet);
        Assert.False(eredmeny.Lezaras.Sikeres);
        Assert.Contains("DWH 20", eredmeny.Lezaras.Uzenet, StringComparison.Ordinal);
        Assert.Null(Assert.Single(_csomagtar.Mentesek).KuldesLogId);
        Assert.Null(_kuldesek.Letrehozott);
        Assert.Empty(_feltolto.Hivasok);
    }

    [Fact]
    public async Task FR12_R17_dry_run_Deperson_hibanal_hibas_ERRORS_sor_kuldes_nelkul_csomag_nincs()
    {
        _levalogato.Sorok[DeperszonalizalandoAllomany.Nev] = [TesztCsomag.MintaSor(DeperszonalizalandoAllomany, 0)];
        _deperson.Hiba = new DepersonHibaException(DepersonHibaOka.ErrorCode, "szhely", "A Deperson hibát jelzett (ErrorCode 2202).", 400, "2202");

        var eredmeny = await Folyamat().DryRunAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(DryRunKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.False(eredmeny.Lezaras.Sikeres);
        Assert.Contains("2202", eredmeny.Uzenet, StringComparison.Ordinal);
        Assert.Same(_deperson.Hiba, eredmeny.Kivetel);
        Assert.Null(Assert.Single(_hibaNaplo.Bejegyzesek).KuldesLogId);
        Assert.Empty(_csomagtar.Mentesek);
        Assert.Null(_kuldesek.Letrehozott);
    }

    [Fact]
    public async Task FR12_NFR30_dry_run_varatlan_hiba_uzenete_csak_a_tipust_tartalmazza()
    {
        _levalogato.Hiba = new InvalidOperationException("titkos részlet");

        var eredmeny = await Folyamat().DryRunAsync(_szallas, _idoszak, FeladatId, Ct);

        Assert.Equal(DryRunKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.DoesNotContain("titkos", eredmeny.Lezaras.Uzenet, StringComparison.Ordinal);
        Assert.Contains("titkos", Assert.Single(_hibaNaplo.Bejegyzesek).Kivetelek, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR15_a_mai_napot_tartalmazo_idoszak_dry_runja_sem_indul()
    {
        var ma = new KuldesiIdoszak(new DateOnly(2026, 12, 29), new DateOnly(2027, 1, 1));

        await Assert.ThrowsAsync<ArgumentException>(() => Folyamat().DryRunAsync(_szallas, ma, FeladatId, Ct));
        await Assert.ThrowsAsync<ArgumentException>(() => Folyamat().LancUjrainditasAsync(_szallas, ma, FeladatId, Ct));
    }

    [Fact]
    public async Task BR55_dry_run_leallitaskor_a_megszakitas_tovabbmegy_hibanaplo_nelkul()
    {
        using var cts = new CancellationTokenSource();
        _levalogato.Muvelet = () => cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => Folyamat().DryRunAsync(_szallas, _idoszak, FeladatId, cts.Token));

        Assert.Empty(_hibaNaplo.Bejegyzesek);
    }

    private static FeladatKuldes Sikeres(int id, DateOnly ig) =>
        new(id, _szallas.AdatkorId, new KuldesiIdoszak(ig.AddDays(-1), ig), FolyamatStatusz.Sikeres);

    private static KuldesLog SikeresLog(string? checksum) =>
        new(1, new DateOnly(2026, 12, 28), new DateOnly(2026, 12, 28), 0, checksum, "x.tar.gz", false, FolyamatStatusz.Sikeres, "DOC-1", "g", null, null, _szallas.AdatkorId, null);

    private KuldesFolyamat Folyamat() => Folyamat(_feltolto);

    private KuldesFolyamat Folyamat(IDwhFeltolto feltolto) => new(
        _kuldesek,
        _levalogato,
        _deperson,
        _tarGz,
        _csomagtar,
        feltolto,
        _hibaNaplo,
        _statusz,
        new KuldesBeallitasok("735638", "735638", "1.0", "1.0.622.0"),
        new RogzitettIdo(_most),
        _zona);

    private sealed class KamuKuldesek : IKuldesLogRepository
    {
        private int? _allapot;

        public List<FeladatKuldes> FeladatKuldesek { get; } = [];

        public List<int> KorabbiSorszamok { get; } = [];

        public KuldesLog? UtolsoSikeres { get; set; }

        public int? KertAdatkor { get; private set; }

        public UjKuldesLog? Letrehozott { get; private set; }

        public List<(AllapotValtas Valtas, KuldesLogAdatok? Mezok)> Valtasok { get; } = [];

        public List<int> Allapotok => Letrehozott is null ? [] : [Csomagelokeszites, .. Valtasok.Select(v => v.Valtas.UjStatusz)];

        public Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken)
        {
            KertAdatkor = adatkorId;
            return Task.FromResult<IReadOnlyList<FeladatKuldes>>([.. FeladatKuldesek]);
        }

        public Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken) => Task.FromResult(UtolsoSikeres);

        public Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<int>>([.. KorabbiSorszamok]);

        public Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken)
        {
            Assert.Equal(FeladatId, kuldesFeladatId);
            Letrehozott = kuldes;
            _allapot = Csomagelokeszites;
            return Task.FromResult(UjKuldesId);
        }

        public Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken)
        {
            // Mint a valós repó: az állapotgép és az optimista ütközésvizsgálat (BR-52, BR-53).
            Assert.Equal(UjKuldesId, valtas.KuldesLogId);
            Assert.Equal(_allapot, valtas.RegiStatusz);
            Assert.True(AllapotGep.Megengedett(valtas.RegiStatusz, valtas.UjStatusz, valtas.Forras), $"{valtas.RegiStatusz} → {valtas.UjStatusz}");
            _allapot = valtas.UjStatusz;
            Valtasok.Add((valtas, mezok));
            return Task.CompletedTask;
        }

        public Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class KamuLevalogato : ILevalogato
    {
        public Dictionary<string, List<Dictionary<string, object?>>> Sorok { get; } = new(StringComparer.Ordinal);

        public Exception? Hiba { get; set; }

        public Action? Muvelet { get; set; }

        public Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> LevalogatAsync(
            AllomanyLeiro allomany,
            KuldesiIdoszak idoszak,
            CancellationToken cancellationToken)
        {
            Assert.Equal(_idoszak, idoszak);
            Muvelet?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            if (Hiba is not null)
            {
                throw Hiba;
            }

            return Task.FromResult<IReadOnlyList<IReadOnlyDictionary<string, object?>>>(
                Sorok.TryGetValue(allomany.Nev, out var sorok) ? [.. sorok] : []);
        }
    }

    private sealed class KamuDeperson : IDeperson
    {
        public List<(AllomanyLeiro Allomany, string CsomagMappa, DateOnly FutasNapja)> Hivasok { get; } = [];

        public Func<string, string> Atalakitas { get; set; } = t => t;

        public Exception? Hiba { get; set; }

        public Task<string> DeperszonalizalAsync(
            AllomanyLeiro allomany,
            string tartalom,
            string csomagMappa,
            DateOnly futasNapja,
            CancellationToken cancellationToken)
        {
            Hivasok.Add((allomany, csomagMappa, futasNapja));
            return Hiba is null ? Task.FromResult(Atalakitas(tartalom)) : Task.FromException<string>(Hiba);
        }
    }

    private sealed class KamuTarGz : ITarGzIro
    {
        public List<IReadOnlyList<CsomagAllomany>> Hivasok { get; } = [];

        public List<byte[]> Eredmenyek { get; } = [];

        public byte[] Ir(IReadOnlyList<CsomagAllomany> allomanyok, DateTimeOffset idopont)
        {
            Hivasok.Add(allomanyok);
            var bajtok = Encoding.UTF8.GetBytes(string.Join("/", allomanyok.Select(a => a.Nev + ":" + a.Tartalom.Length)));
            Eredmenyek.Add(bajtok);
            return bajtok;
        }
    }

    private sealed class KamuCsomagtar : ICsomagtar
    {
        public List<(int? KuldesLogId, int FeladatId, string Fajlnev, byte[] Tartalom)> Mentesek { get; } = [];

        public Task MentAsync(int? kuldesLogId, int kuldesFeladatId, string fajlnev, ReadOnlyMemory<byte> tartalom, CancellationToken cancellationToken)
        {
            Mentesek.Add((kuldesLogId, kuldesFeladatId, fajlnev, tartalom.ToArray()));
            return Task.CompletedTask;
        }
    }

    private sealed class KamuFeltolto : IDwhFeltolto
    {
        public List<(FeltoltesMetaadat Metaadat, ReadOnlyMemory<byte>? Tartalom)> Hivasok { get; } = [];

        public FeltoltesEredmeny Eredmeny { get; set; } = new FeltoltesEredmeny.Atvett("DOC-1", 60);

        public Exception? Hiba { get; set; }

        public Task<FeltoltesEredmeny> FeltoltAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken)
        {
            Hivasok.Add((metaadat, tartalom));
            return Hiba is null ? Task.FromResult(Eredmeny) : Task.FromException<FeltoltesEredmeny>(Hiba);
        }
    }

    // Minden kísérlet a megszakításig (az időkorlátig) vár: válasz nélküli kísérlet (BR-61a).
    private sealed class IdotullepoKiserlet : IDwhFeltoltesKiserlet
    {
        public int Hivasok { get; private set; }

        public async Task<FeltoltesKiserletEredmeny> KiserelAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken)
        {
            Hivasok++;
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            throw new InvalidOperationException("Nem érhető el.");
        }
    }

    // A BR-51 státuszlekérdezés: a kért új állapotot a küldéslistába írja, mint a valós lekérdezés az állapotváltással.
    private sealed class KamuStatusz(KamuKuldesek kuldesek) : IStatuszLekerdezes
    {
        public Dictionary<int, int> UjAllapot { get; } = [];

        public List<int> Lekerdezettek { get; } = [];

        public Task<StatuszLekerdezesEredmeny> LekerdezAsync(FeladatKuldes kuldes, int kuldesFeladatId, CancellationToken cancellationToken)
        {
            Assert.Equal(FeladatId, kuldesFeladatId);
            Lekerdezettek.Add(kuldes.KuldesLogId);
            var uj = UjAllapot.GetValueOrDefault(kuldes.KuldesLogId, kuldes.FolyamatStatuszId);
            var i = kuldesek.FeladatKuldesek.FindIndex(k => k.KuldesLogId == kuldes.KuldesLogId);
            kuldesek.FeladatKuldesek[i] = kuldes with { FolyamatStatuszId = uj };
            var kimenet = StatuszLekerdezes.FuggoE(uj) ? StatuszLekerdezesKimenet.Fuggo : SikeresE(uj) ? StatuszLekerdezesKimenet.Lezarult : StatuszLekerdezesKimenet.DwhHiba;
            return Task.FromResult(new StatuszLekerdezesEredmeny(kuldes.KuldesLogId, "SZALLAS", "DOC-9", kimenet, kuldes.FolyamatStatuszId, uj, "DWH-státusz: " + uj));
        }

        public Task<IReadOnlyList<StatuszLekerdezesEredmeny>> FuggoketAsync(int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<StatuszLekerdezesEredmeny?> EgyetAsync(int kuldesLogId, int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken) =>
            throw new NotSupportedException();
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

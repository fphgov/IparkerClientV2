using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Tests.Feladat;

/// <summary>
/// A feladat-validáció (FR-19, SPEC 5.2, pontosítás 0.11), típusonként.
/// </summary>
public sealed class FeladatValidacioTests
{
    private const int Szallas = 3;
    private const int Uzlet = 6;

    private static readonly DateOnly _tegnap = new(2026, 12, 23);

    // Szállás: az utolsó sikeres küldés 2026-12-20-ig tart; az üzletnél függő küldés van.
    private static readonly FeladatKuldes[] _alap =
    [
        K(100, Sikeres, 1, 10),
        K(101, Figyelmeztetes, 11, 20),
        K(102, Sikeres, 1, 20, adatkor: Uzlet),
        K(103, Feltoltve, 21, 22, adatkor: Uzlet, doc: "DOC-103"),
    ];

    [Fact]
    public void FR19_NapiKuldes_kezi_forrassal_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(new(FeladatTipus.NapiKuldes, FeladatForras.Kezi)), FeladatHibaOka.NemMegengedettForras);
    }

    [Theory]
    [InlineData(FeladatTipus.PotloKuldes)]
    [InlineData(FeladatTipus.DryRun)]
    [InlineData(FeladatTipus.Ujrakuldes)]
    [InlineData(FeladatTipus.LancUjrainditas)]
    [InlineData(FeladatTipus.KuldesLezarasa)]
    [InlineData(FeladatTipus.Kapcsolatteszt)]
    [InlineData(FeladatTipus.LancIgazitas)]
    public void FR19_kezi_tipus_utemezett_forrassal_ervenytelen(FeladatTipus tipus)
    {
        var eredmeny = Ellenoriz(new(tipus, FeladatForras.Utemezett));

        Assert.Contains(FeladatHibaOka.NemMegengedettForras, Okok(eredmeny));
    }

    [Theory]
    [InlineData(FeladatTipus.PotloKuldes)]
    [InlineData(FeladatTipus.DryRun)]
    [InlineData(FeladatTipus.Ujrakuldes)]
    [InlineData(FeladatTipus.LancUjrainditas)]
    [InlineData(FeladatTipus.KuldesLezarasa)]
    [InlineData(FeladatTipus.LancIgazitas)]
    public void FR19_adatkorhoz_kotott_tipus_adatkor_nelkul_ervenytelen(FeladatTipus tipus)
    {
        var eredmeny = Ellenoriz(new(tipus, FeladatForras.Kezi));

        Assert.Contains(FeladatHibaOka.AdatkorHianyzik, Okok(eredmeny));
    }

    [Fact]
    public void FR19_ismeretlen_adatkor_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes, adatkor: 99)), FeladatHibaOka.IsmeretlenAdatkor);
    }

    [Theory]
    [InlineData(FeladatTipus.Ujrakuldes, null)]
    [InlineData(FeladatTipus.LancUjrainditas, "")]
    [InlineData(FeladatTipus.KuldesLezarasa, "   ")]
    [InlineData(FeladatTipus.LancIgazitas, "\t\n")]
    public void FR19_indoklas_kotelezo_es_szokoz_nem_indoklas(FeladatTipus tipus, string? indoklas)
    {
        var eredmeny = Ellenoriz(Kezi(tipus) with { Indoklas = indoklas });

        Assert.Contains(FeladatHibaOka.IndoklasHianyzik, Okok(eredmeny));
    }

    [Fact]
    public void FR19_indoklas_legfeljebb_1000_karakter()
    {
        var hatar = Kezi(FeladatTipus.LancUjrainditas) with { Indoklas = new string('x', FeladatValidacio.IndoklasMaxHossz) };
        var tul = hatar with { Indoklas = new string('x', FeladatValidacio.IndoklasMaxHossz + 1) };

        AssertErvenyes(Ellenoriz(hatar));
        AssertErvenytelen(Ellenoriz(tul), FeladatHibaOka.IndoklasTulHosszu);
    }

    [Fact]
    public void FR19_nem_ertelmezett_parameter_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.LancUjrainditas) with { KuldesLogId = 101 }),
            FeladatHibaOka.NemErtelmezettParameter);
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.DryRun) with { DwhForras = IntervallumForrasa.SupportKozles }),
            FeladatHibaOka.NemErtelmezettParameter);
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.DryRun) with { ElonezetFeladatId = 5 }),
            FeladatHibaOka.NemErtelmezettParameter);
    }

    [Fact]
    public void FR19_formai_hibak_egyutt_jelennek_meg()
    {
        var eredmeny = Ellenoriz(new(FeladatTipus.Ujrakuldes, FeladatForras.Utemezett, Tol: Nap(1)));

        AssertErvenytelen(
            eredmeny,
            FeladatHibaOka.NemMegengedettForras,
            FeladatHibaOka.AdatkorHianyzik,
            FeladatHibaOka.IndoklasHianyzik,
            FeladatHibaOka.NemErtelmezettParameter);
    }

    [Fact]
    public void FR01_NapiKuldes_utemezett_fuggo_kuldes_mellett_is_ervenyes_mert_a_BR51_et_a_vegrehajtas_kezeli()
    {
        AssertErvenyes(Ellenoriz(new(FeladatTipus.NapiKuldes, FeladatForras.Utemezett)));
        AssertErvenyes(Ellenoriz(new(FeladatTipus.NapiKuldes, FeladatForras.Utemezett, AdatkorId: Uzlet)));
    }

    [Fact]
    public void FR10_StatuszLekerdezes_fuggo_kuldesre_ervenyes_kezzel_es_utemezve()
    {
        AssertErvenyes(Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, AdatkorId: Uzlet, KuldesLogId: 103)));
        AssertErvenyes(Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Utemezett)));
    }

    [Fact]
    public void FR10_StatuszLekerdezes_lezart_kuldesre_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, KuldesLogId: 101)),
            FeladatHibaOka.KuldesNemFuggo,
            FeladatHibaOka.NincsDokumentumAzonosito);
    }

    [Fact]
    public void FR10_StatuszLekerdezes_dokumentumazonosito_nelkul_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [K(200, Feldolgozas, 21, 22)];

        AssertErvenytelen(
            Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, KuldesLogId: 200), kuldesek),
            FeladatHibaOka.NincsDokumentumAzonosito);
    }

    [Fact]
    public void FR10_StatuszLekerdezes_mas_adatkor_kuldesere_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, AdatkorId: Szallas, KuldesLogId: 103)),
            FeladatHibaOka.KuldesNemTalalhato);
    }

    [Fact]
    public void FR10_StatuszLekerdezes_kuldes_nelkul_csak_fuggo_kuldes_mellett_ervenyes()
    {
        AssertErvenytelen(
            Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, AdatkorId: Szallas)),
            FeladatHibaOka.NincsFuggoKuldes);
        AssertErvenyes(Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Kezi, AdatkorId: Uzlet)));
    }

    [Fact]
    public void FR03_utemezett_StatuszLekerdezes_fuggo_kuldes_nelkul_is_ervenyes()
    {
        AssertErvenyes(Ellenoriz(new(FeladatTipus.StatuszLekerdezes, FeladatForras.Utemezett, AdatkorId: Szallas)));
    }

    [Fact]
    public void FR11_PotloKuldes_ervenyes_a_BR10_szerinti_idoszakkal()
    {
        var eredmeny = Ellenoriz(Kezi(FeladatTipus.PotloKuldes));

        Assert.Equal(new KuldesiIdoszak(Nap(21), Nap(23)), AssertErvenyes(eredmeny).Idoszak);
    }

    [Fact]
    public void FR11_PotloKuldes_idoszak_kezzel_nem_adhato_meg()
    {
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.PotloKuldes) with { Tol = Nap(21), Ig = Nap(22) }),
            FeladatHibaOka.NemErtelmezettParameter);
    }

    [Theory]
    [InlineData(Csomagelokeszites)]
    [InlineData(KuldesInditasa)]
    [InlineData(Feltoltve)]
    [InlineData(Feldolgozas)]
    public void FR19_BR51_PotloKuldes_fuggo_vagy_futo_kuldesnel_ervenytelen(int statusz)
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, statusz, 21, 22)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek), FeladatHibaOka.FolyamatbanLevoKuldes);
    }

    [Fact]
    public void BR57_PotloKuldes_bizonytalan_kuldesnel_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, Bizonytalan, 21, 22)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek), FeladatHibaOka.BizonytalanKuldes);
    }

    [Fact]
    public void BR55_PotloKuldes_feltoltes_kozben_megszakadt_kuldesnel_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, Megszakadt, 21, 22, megszakadt: true)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek), FeladatHibaOka.MegszakadtFeltoltes);
    }

    [Fact]
    public void BR55_PotloKuldes_elokeszites_kozben_megszakadt_kuldes_nem_blokkol()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, Megszakadt, 21, 22)];

        AssertErvenyes(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek));
    }

    [Fact]
    public void BR55_BR57_az_utolso_sikeres_kuldes_elotti_903_es_901_nem_blokkol()
    {
        FeladatKuldes[] kuldesek =
        [
            K(90, Bizonytalan, 1, 10),
            K(91, Megszakadt, 1, 10, megszakadt: true),
            .. _alap,
        ];

        AssertErvenyes(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek));
    }

    [Fact]
    public void BR13_PotloKuldes_sikeres_kuldes_nelkul_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [K(1, SikertelenFeltoltes, 1, 10)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek), FeladatHibaOka.NincsSikeresKuldes);
    }

    [Fact]
    public void BR10_PotloKuldes_naprakesz_lancnal_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [K(1, Sikeres, 1, 23)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek), FeladatHibaOka.LancNaprakesz);
    }

    [Fact]
    public void BR12_PotloKuldes_hibas_kuldes_utan_a_hibas_idoszak_ujra_benne_van()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, CsomagHibas, 21, 22)];

        var eredmeny = Ellenoriz(Kezi(FeladatTipus.PotloKuldes), kuldesek);

        Assert.Equal(new KuldesiIdoszak(Nap(21), Nap(23)), AssertErvenyes(eredmeny).Idoszak);
    }

    [Fact]
    public void FR19_masik_adatkor_fuggo_kuldese_nem_blokkol()
    {
        // Az üzletnek függő küldése van (103), a szállás pótló küldése ettől érvényes.
        AssertErvenyes(Ellenoriz(Kezi(FeladatTipus.PotloKuldes, adatkor: Szallas)));
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.PotloKuldes, adatkor: Uzlet)), FeladatHibaOka.FolyamatbanLevoKuldes);
    }

    [Fact]
    public void FR12_DryRun_idoszak_nelkul_a_BR10_szerinti_idoszakkal_fuggo_kuldes_mellett_is_ervenyes()
    {
        var eredmeny = Ellenoriz(Kezi(FeladatTipus.DryRun, adatkor: Uzlet));

        Assert.Equal(new KuldesiIdoszak(Nap(21), Nap(23)), AssertErvenyes(eredmeny).Idoszak);
    }

    [Fact]
    public void FR12_DryRun_megadott_idoszakkal_ervenyes()
    {
        var eredmeny = Ellenoriz(Kezi(FeladatTipus.DryRun) with { Tol = Nap(5), Ig = Nap(23) });

        Assert.Equal(new KuldesiIdoszak(Nap(5), Nap(23)), AssertErvenyes(eredmeny).Idoszak);
    }

    [Fact]
    public void BR15_DryRun_ma_vegzodo_idoszak_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.DryRun) with { Tol = Nap(20), Ig = Nap(24) }),
            FeladatHibaOka.IdoszakJovobeli);
    }

    [Fact]
    public void R18_DryRun_forditott_idoszak_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.DryRun) with { Tol = Nap(10), Ig = Nap(9) }),
            FeladatHibaOka.IdoszakForditott);
    }

    [Fact]
    public void FR12_DryRun_csak_az_egyik_vegevel_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.DryRun) with { Ig = Nap(9) }), FeladatHibaOka.IdoszakHianyos);
    }

    [Fact]
    public void BR13_DryRun_idoszak_nelkul_sikeres_kuldes_hianyaban_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.DryRun), []), FeladatHibaOka.NincsSikeresKuldes);
    }

    [Fact]
    public void BR40_Ujrakuldes_az_utolso_sikeres_kuldes_idoszakaval_ervenyes()
    {
        var eredmeny = Ellenoriz(Kezi(FeladatTipus.Ujrakuldes) with { KuldesLogId = 101 });

        Assert.Equal(new KuldesiIdoszak(Nap(11), Nap(20)), AssertErvenyes(eredmeny).Idoszak);
        AssertErvenyes(Ellenoriz(Kezi(FeladatTipus.Ujrakuldes)));
    }

    [Fact]
    public void BR40_Ujrakuldes_nem_az_utolso_sikeres_kuldesre_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.Ujrakuldes) with { KuldesLogId = 100 }),
            FeladatHibaOka.NemUtolsoSikeres);
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.Ujrakuldes) with { KuldesLogId = 999 }),
            FeladatHibaOka.KuldesNemTalalhato);
    }

    [Fact]
    public void BR13_Ujrakuldes_sikeres_kuldes_nelkul_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.Ujrakuldes), []), FeladatHibaOka.NincsSikeresKuldes);
    }

    [Fact]
    public void BR51_BR57_Ujrakuldes_fuggo_es_bizonytalan_kuldesnel_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, Bizonytalan, 21, 21), K(111, Feldolgozas, 21, 22)];

        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.Ujrakuldes), kuldesek),
            FeladatHibaOka.FolyamatbanLevoKuldes,
            FeladatHibaOka.BizonytalanKuldes);
    }

    [Fact]
    public void BR33_FR14_LancUjrainditas_indoklassal_ervenyes_a_BR10_szerinti_idoszakkal()
    {
        var eredmeny = Ellenoriz(Kezi(FeladatTipus.LancUjrainditas));

        Assert.Equal(new KuldesiIdoszak(Nap(21), Nap(23)), AssertErvenyes(eredmeny).Idoszak);
    }

    [Fact]
    public void BR10_FR14_LancUjrainditas_naprakesz_lancnal_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [K(1, Sikeres, 1, 23)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.LancUjrainditas), kuldesek), FeladatHibaOka.LancNaprakesz);
    }

    [Fact]
    public void BR13_FR14_LancUjrainditas_sikeres_kuldes_nelkul_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.LancUjrainditas), []), FeladatHibaOka.NincsSikeresKuldes);
    }

    [Fact]
    public void BR51_BR55_LancUjrainditas_fuggo_vagy_megszakadt_kuldesnel_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, Megszakadt, 21, 21, megszakadt: true), K(111, Feltoltve, 21, 22)];

        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.LancUjrainditas), kuldesek),
            FeladatHibaOka.FolyamatbanLevoKuldes,
            FeladatHibaOka.MegszakadtFeltoltes);
    }

    [Fact]
    public void FR15_KuldesLezarasa_megszakadt_kuldesre_ervenyes()
    {
        FeladatKuldes[] kuldesek = [.. _alap, K(110, Megszakadt, 21, 22, megszakadt: true)];

        AssertErvenyes(Ellenoriz(Kezi(FeladatTipus.KuldesLezarasa) with { KuldesLogId = 110 }, kuldesek));
    }

    [Theory]
    [InlineData(Sikeres)]
    [InlineData(SikertelenFeltoltes)]
    [InlineData(Bizonytalan)]
    [InlineData(Elvetve)]
    [InlineData(Feltoltve)]
    public void FR15_KuldesLezarasa_nem_megszakadt_kuldesre_ervenytelen(int statusz)
    {
        FeladatKuldes[] kuldesek = [K(110, statusz, 21, 22)];

        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.KuldesLezarasa) with { KuldesLogId = 110 }, kuldesek),
            FeladatHibaOka.KuldesNemZarhatoLe);
    }

    [Fact]
    public void FR15_KuldesLezarasa_kuldes_nelkul_vagy_mas_adatkor_kuldesere_ervenytelen()
    {
        FeladatKuldes[] kuldesek = [K(110, Megszakadt, 21, 22, adatkor: Uzlet)];

        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.KuldesLezarasa), kuldesek), FeladatHibaOka.KuldesHianyzik);
        AssertErvenytelen(
            Ellenoriz(Kezi(FeladatTipus.KuldesLezarasa) with { KuldesLogId = 110 }, kuldesek),
            FeladatHibaOka.KuldesNemTalalhato);
    }

    [Fact]
    public void FR16_Kapcsolatteszt_mindig_ervenyes_adatkor_nelkul()
    {
        AssertErvenyes(Ellenoriz(new(FeladatTipus.Kapcsolatteszt, FeladatForras.Kezi)));
        AssertErvenytelen(
            Ellenoriz(new(FeladatTipus.Kapcsolatteszt, FeladatForras.Kezi, AdatkorId: Szallas)),
            FeladatHibaOka.AdatkorNemAdhatoMeg);
    }

    [Fact]
    public void FR18_NY08_TeljesTablaKuldes_nem_tamogatott()
    {
        AssertErvenytelen(Ellenoriz(Kezi(FeladatTipus.TeljesTablaKuldes)), FeladatHibaOka.NemTamogatott);
    }

    [Fact]
    public void BR59d_LancIgazitas_elonezet_es_vegrehajtas_ervenyes_a_DWH_szerinti_idoszakkal()
    {
        var elonezet = LancIgazitas();

        Assert.Equal(new KuldesiIdoszak(Nap(11), Nap(20)), AssertErvenyes(Ellenoriz(elonezet)).Idoszak);
        AssertErvenyes(Ellenoriz(elonezet with { ElonezetFeladatId = 42 }));
    }

    [Fact]
    public void FR21_LancIgazitas_idoszak_es_forras_nelkul_ervenytelen()
    {
        AssertErvenytelen(
            Ellenoriz(LancIgazitas() with { Tol = null, Ig = null, DwhForras = null }),
            FeladatHibaOka.IdoszakHianyos,
            FeladatHibaOka.DwhForrasHianyzik);
    }

    [Fact]
    public void BR15_LancIgazitas_jovobeli_idoszak_ervenytelen()
    {
        AssertErvenytelen(Ellenoriz(LancIgazitas() with { Ig = Nap(24) }), FeladatHibaOka.IdoszakJovobeli);
    }

    [Fact]
    public void FR19_BR59d_LancIgazitas_fuggo_kuldesnel_ervenytelen_bizonytalannal_nem()
    {
        FeladatKuldes[] bizonytalan = [.. _alap, K(110, Bizonytalan, 21, 22)];
        FeladatKuldes[] fuggo = [.. _alap, K(110, Feldolgozas, 21, 22)];

        AssertErvenyes(Ellenoriz(LancIgazitas(), bizonytalan));
        AssertErvenytelen(Ellenoriz(LancIgazitas(), fuggo), FeladatHibaOka.FolyamatbanLevoKuldes);
    }

    [Theory]
    [InlineData("NapiKuldes", FeladatTipus.NapiKuldes)]
    [InlineData("StatuszLekerdezes", FeladatTipus.StatuszLekerdezes)]
    [InlineData("PotloKuldes", FeladatTipus.PotloKuldes)]
    [InlineData("DryRun", FeladatTipus.DryRun)]
    [InlineData("Ujrakuldes", FeladatTipus.Ujrakuldes)]
    [InlineData("LancUjrainditas", FeladatTipus.LancUjrainditas)]
    [InlineData("KuldesLezarasa", FeladatTipus.KuldesLezarasa)]
    [InlineData("Kapcsolatteszt", FeladatTipus.Kapcsolatteszt)]
    [InlineData("TeljesTablaKuldes", FeladatTipus.TeljesTablaKuldes)]
    [InlineData("LancIgazitas", FeladatTipus.LancIgazitas)]
    public void Tipusnev_a_SPEC_8_2_szerint_olvashato(string szoveg, FeladatTipus vart)
    {
        Assert.True(FeladatTipusok.TryOlvas(szoveg, out var tipus));
        Assert.Equal(vart, tipus);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("potlokuldes")]
    [InlineData("2")]
    [InlineData("Ismeretlen")]
    public void Tipusnev_csak_pontos_egyezessel_olvashato(string? szoveg)
    {
        Assert.False(FeladatTipusok.TryOlvas(szoveg, out var tipus));
        Assert.Null(tipus);
    }

    [Theory]
    [InlineData(FeladatAllapot.Varakozik, true)]
    [InlineData(FeladatAllapot.Fut, false)]
    [InlineData(FeladatAllapot.Kesz, false)]
    [InlineData(FeladatAllapot.Hibas, false)]
    [InlineData(FeladatAllapot.Visszavonva, false)]
    [InlineData(null, false)]
    public void FR17_csak_varakozo_feladat_vonhato_vissza(string? allapot, bool vart)
    {
        Assert.Equal(vart, FeladatAllapot.Visszavonhato(allapot));
    }

    private static FeladatValidacioEredmeny Ellenoriz(FeladatKeres keres, IReadOnlyCollection<FeladatKuldes>? kuldesek = null) =>
        FeladatValidacio.Ellenoriz(keres, kuldesek ?? _alap, _tegnap);

    private static FeladatKeres Kezi(FeladatTipus tipus, int adatkor = Szallas) =>
        new(tipus, FeladatForras.Kezi, AdatkorId: adatkor, Indoklas: "Szintetikus indoklás");

    private static FeladatKeres LancIgazitas() =>
        Kezi(FeladatTipus.LancIgazitas) with { Tol = Nap(11), Ig = Nap(20), DwhForras = IntervallumForrasa.SupportKozles };

    private static FeladatKuldes K(
        int id,
        int statusz,
        int tolNap,
        int igNap,
        int adatkor = Szallas,
        string? doc = null,
        bool megszakadt = false) =>
        new(id, adatkor, new KuldesiIdoszak(Nap(tolNap), Nap(igNap)), statusz, doc, megszakadt);

    private static DateOnly Nap(int nap) => new(2026, 12, nap);

    private static IReadOnlyList<FeladatHibaOka> Okok(FeladatValidacioEredmeny eredmeny) =>
        Assert.IsType<FeladatValidacioEredmeny.Ervenytelen>(eredmeny).Okok;

    private static FeladatValidacioEredmeny.Ervenyes AssertErvenyes(FeladatValidacioEredmeny eredmeny) =>
        Assert.IsType<FeladatValidacioEredmeny.Ervenyes>(eredmeny);

    private static void AssertErvenytelen(FeladatValidacioEredmeny eredmeny, params FeladatHibaOka[] vart) =>
        Assert.Equal(vart, Okok(eredmeny));
}

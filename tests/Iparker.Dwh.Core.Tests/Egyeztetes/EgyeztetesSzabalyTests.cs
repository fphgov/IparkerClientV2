using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Tests.Idoszak;

namespace Iparker.Dwh.Core.Tests.Egyeztetes;

/// <summary>
/// Az egyeztetés döntéslogikája (SPEC 6.9a: BR-57, BR-58, BR-59, BR-59a, BR-59b, BR-59c) és a lánc-igazítás előnézete
/// (BR-59d). A checksumok szintetikusak.
/// </summary>
public sealed class EgyeztetesSzabalyTests
{
    private static readonly DateTimeOffset _most = new(2026, 12, 24, 13, 0, 0, TimeSpan.Zero);

    private static readonly DwhIntervallum _dwh203 = new(
        Idoszak(2026, 12, 10, 2026, 12, 11),
        IntervallumForrasa.Hibauzenet203,
        "Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)");

    private readonly EgyeztetesSzabaly _szabaly = new(new AllapotGep(new RogzitettIdo(_most)));

    [Fact]
    public void BR59c_regresszio_automatikus_egyeztetessel_10144_sikeres_10145_elvetett_folytatas_1212_tol()
    {
        var dontes = _szabaly.Dont(RegresszioKiindulas(), _dwh203, ValtasForrasa.Egyeztetes, maiEgyeztetesekSzama: 0);

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(dontes);
        Assert.Equal(
            [(10144, (int?)FolyamatStatusz.SikertelenFeltoltes, FolyamatStatusz.Sikeres), (10145, FolyamatStatusz.CsomagHibas, FolyamatStatusz.Elvetve)],
            javitas.Valtasok.Select(v => (v.KuldesLogId, v.RegiStatusz, v.UjStatusz)));
        Assert.All(javitas.Valtasok, v => Assert.Equal(ValtasForrasa.Egyeztetes, v.Forras));
        Assert.Equal(10144, javitas.IgazoltKuldesLogId);
        Assert.Equal("DWH203-10144", javitas.UjUzenetAzonosito);
        Assert.Equal("c10144", javitas.ElozoChecksum);
        Assert.Equal(new DateOnly(2026, 12, 12), javitas.KovetkezoTol);

        // A pótlást a következő napi küldés végzi a BR-10 szerint (D-17).
        var kovetkezo = IdoszakSzabaly.Szamol(javitas.KovetkezoTol.AddDays(-1), new DateOnly(2026, 12, 13));
        Assert.Equal(new IdoszakEredmeny.Kuldendo(Idoszak(2026, 12, 12, 2026, 12, 13)), kovetkezo);
    }

    [Fact]
    public void BR59c_regresszio_lanc_igazitassal_ugyanaz_a_vegeredmeny_kezi_jelolessel()
    {
        var dwh = _dwh203 with { Forras = IntervallumForrasa.SupportKozles, Uzenet = null };

        var dontes = _szabaly.Dont(RegresszioKiindulas(), dwh, ValtasForrasa.LancIgazitas, maiEgyeztetesekSzama: 0);

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(dontes);
        Assert.Equal(
            [(10144, FolyamatStatusz.Sikeres), (10145, FolyamatStatusz.Elvetve)],
            javitas.Valtasok.Select(v => (v.KuldesLogId, v.UjStatusz)));
        Assert.All(javitas.Valtasok, v => Assert.Equal(ValtasForrasa.LancIgazitas, v.Forras));
        Assert.Equal("KEZI-10144-DWH203", javitas.UjUzenetAzonosito);
        Assert.Contains("DWH által igazolt (kézi)", javitas.Valtasok[0].Uzenet, StringComparison.Ordinal);
        Assert.Equal("c10144", javitas.ElozoChecksum);
        Assert.Equal(new DateOnly(2026, 12, 12), javitas.KovetkezoTol);
    }

    [Theory]
    [InlineData(FolyamatStatusz.Bizonytalan)]
    [InlineData(FolyamatStatusz.SikertelenFeltoltes)]
    [InlineData(FolyamatStatusz.Megszakadt)]
    public void BR59_pontosan_AB_idoszaku_903_60_901_kuldes_sikeres_lesz(int statusz)
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 11, statusz, "c2"),
        ];

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));

        var valtas = Assert.Single(javitas.Valtasok);
        Assert.Equal((2, (int?)statusz, FolyamatStatusz.Sikeres), (valtas.KuldesLogId, valtas.RegiStatusz, valtas.UjStatusz));
    }

    [Fact]
    public void BR59_csak_az_igazolt_utani_203_210_kuldes_lesz_elvetett()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 10, FolyamatStatusz.HibasIdoIntervallum, "c2"),
            K(3, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c3"),
            K(4, 2026, 12, 10, 2026, 12, 12, FolyamatStatusz.HibasIdoIntervallum, "c4"),
            K(5, 2026, 12, 10, 2026, 12, 13, FolyamatStatusz.SikertelenFeltoltes, "c5"),
            K(6, 2026, 12, 10, 2026, 12, 14, FolyamatStatusz.CsomagHibas, "c6"),
        ];

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));

        Assert.Equal(
            [(3, FolyamatStatusz.Sikeres), (4, FolyamatStatusz.Elvetve), (6, FolyamatStatusz.Elvetve)],
            javitas.Valtasok.Select(v => (v.KuldesLogId, v.UjStatusz)));
        Assert.Contains("igazolt 3 küldésre", javitas.Valtasok[1].Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR59_tobb_jelolt_kozul_a_legutolso_az_igazolt_a_bemenet_sorrendjetol_fuggetlenul()
    {
        KuldesAllapot[] kuldesek =
        [
            K(3, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c3"),
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.SikertelenFeltoltes, "c2"),
        ];

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));

        Assert.Equal(3, javitas.IgazoltKuldesLogId);
        Assert.Equal("c3", javitas.ElozoChecksum);
        Assert.Single(javitas.Valtasok);
    }

    [Fact]
    public void BR59_az_igazolt_kuldes_esemenye_tartalmazza_az_intervallumot_a_forrast_es_a_DWH_uzenetet()
    {
        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(RegresszioKiindulas(), _dwh203, ValtasForrasa.Egyeztetes, 0, kuldesFeladatId: 77));

        var valtas = javitas.Valtasok[0];
        Assert.Equal(
            "DWH által igazolt [20261210 - 20261211], forrás: Hibauzenet203. "
            + "Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)",
            valtas.Uzenet);
        Assert.Equal(_most, valtas.Idopont);
        Assert.All(javitas.Valtasok, v => Assert.Equal(77, v.KuldesFeladatId));
    }

    [Fact]
    public void BR59_sikeres_kuldes_nelkul_is_igazolhato_a_DWH_szerinti_kuldes()
    {
        KuldesAllapot[] kuldesek = [K(1, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c1")];

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));

        Assert.Equal(1, javitas.IgazoltKuldesLogId);
    }

    [Fact]
    public void BR59_ha_a_kliens_utolso_sikeres_kuldese_is_AB_nincs_teendo()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.SikertelenFeltoltes, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Figyelmeztetes, "c2"),
            K(3, 2026, 12, 12, 2026, 12, 12, FolyamatStatusz.HibasIdoIntervallum, "c3"),
        ];

        Assert.Equal(
            new EgyeztetesDontes.NincsTeendo(2),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Fact]
    public void BR59_ha_nincs_AB_idoszaku_javithato_kuldes_a_lanc_blokkolt()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 9, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c2"),
            K(3, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.CsomagHibas, "c3"),
        ];

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.NincsIlyenKuldes),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Fact]
    public void BR59_az_utolso_sikeres_elotti_AB_kuldes_nem_igazolhato()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c1"),
            K(2, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c2"),
        ];

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.NincsIlyenKuldes),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Fact]
    public void BR59_ha_a_DWH_szerinti_B_kesobbi_minden_ismert_kuldesnel_a_lanc_blokkolt()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 10, FolyamatStatusz.Bizonytalan, "c2"),
        ];

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.DwhElorebbTart),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.DwhElorebbTart),
            _szabaly.Dont([], _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Fact]
    public void BR59_ha_a_kliens_utolso_sikeres_kuldese_kesobb_er_veget_mint_B_a_lanc_blokkolt()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.SikertelenFeltoltes, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 12, FolyamatStatusz.Sikeres, "c2"),
        ];

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.KliensElorebbTart),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Fact]
    public void BR59a_ures_csomagnal_az_igazolt_kuldes_tarolt_lancot_nem_lepteto_checksumja_a_folytatas_alapja()
    {
        // Üres csomag: a KuldesLog.Checksum az előző sikeres küldésé (BR-22).
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c1"),
        ];

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));

        Assert.Equal("c1", javitas.ElozoChecksum);
    }

    [Fact]
    public void BR59_a_meglevo_DWH_documentId_nem_irodik_felul()
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Megszakadt, "c2", "735638_20261212_3"),
        ];

        var javitas = Assert.IsType<EgyeztetesDontes.Javitas>(
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));

        Assert.Null(javitas.UjUzenetAzonosito);
    }

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, true)]
    [InlineData(2, false)]
    [InlineData(3, false)]
    public void BR59b_adatkoronkent_naponta_legfeljebb_ket_automatikus_egyeztetes(int maiEgyeztetesek, bool javithato)
    {
        var dontes = _szabaly.Dont(RegresszioKiindulas(), _dwh203, ValtasForrasa.Egyeztetes, maiEgyeztetesek);

        if (javithato)
        {
            Assert.IsType<EgyeztetesDontes.Javitas>(dontes);
        }
        else
        {
            Assert.Equal(new EgyeztetesDontes.Blokkolt(BlokkolasOka.NapiKorlatElerve), dontes);
        }
    }

    [Fact]
    public void BR59b_a_napi_korlat_a_kezi_lanc_igazitasra_nem_vonatkozik()
    {
        var dontes = _szabaly.Dont(RegresszioKiindulas(), _dwh203, ValtasForrasa.LancIgazitas, maiEgyeztetesekSzama: 5);

        Assert.IsType<EgyeztetesDontes.Javitas>(dontes);
    }

    [Theory]
    [InlineData(FolyamatStatusz.Csomagelokeszites, ValtasForrasa.Egyeztetes)]
    [InlineData(FolyamatStatusz.KuldesInditasa, ValtasForrasa.Egyeztetes)]
    [InlineData(FolyamatStatusz.Feltoltve, ValtasForrasa.LancIgazitas)]
    [InlineData(FolyamatStatusz.Feldolgozas, ValtasForrasa.LancIgazitas)]
    public void BR59d_futo_vagy_fuggo_kuldes_mellett_a_lanc_nem_igazithato(int statusz, ValtasForrasa mod)
    {
        KuldesAllapot[] kuldesek = [.. RegresszioKiindulas(), K(10146, 2026, 12, 10, 2026, 12, 13, statusz, "c10146")];

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.FolyamatbanLevoKuldes),
            _szabaly.Dont(kuldesek, _dwh203, mod, 0));
    }

    [Theory]
    [InlineData(FolyamatStatusz.Elvetve)]
    [InlineData(FolyamatStatusz.HibasIdoIntervallum)]
    [InlineData(FolyamatStatusz.CsomagHibas)]
    [InlineData(22)]
    [InlineData(FolyamatStatusz.Ismeretlen)]
    public void BR59d_kezi_lanc_igazitas_barmely_lezart_nem_sikeres_kuldest_igazolhat_az_automatikus_nem(int statusz)
    {
        KuldesAllapot[] kuldesek =
        [
            K(1, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c1"),
            K(2, 2026, 12, 10, 2026, 12, 11, statusz, "c2"),
        ];

        var kezi = Assert.IsType<EgyeztetesDontes.Javitas>(_szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.LancIgazitas, 0));
        Assert.Equal((2, FolyamatStatusz.Sikeres), (kezi.Valtasok[0].KuldesLogId, kezi.Valtasok[0].UjStatusz));

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.NincsIlyenKuldes),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void BR59a_pontositas_0_25_checksum_nelkuli_igazolt_kuldesre_a_lanc_blokkolt(string? checksum)
    {
        KuldesAllapot[] kuldesek =
        [
            K(10143, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c10143"),
            K(10144, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.SikertelenFeltoltes, checksum),
            K(10145, 2026, 12, 10, 2026, 12, 12, FolyamatStatusz.CsomagHibas, "c10145"),
        ];

        Assert.Equal(
            new EgyeztetesDontes.Blokkolt(BlokkolasOka.HianyzoChecksum),
            _szabaly.Dont(kuldesek, _dwh203, ValtasForrasa.Egyeztetes, 0));
    }

    [Theory]
    [InlineData(ValtasForrasa.Kuldes)]
    [InlineData(ValtasForrasa.StatuszLekerdezes)]
    [InlineData(ValtasForrasa.AdminLezaras)]
    [InlineData(ValtasForrasa.MegszakadtFelismeres)]
    public void Dont_csak_egyeztetes_vagy_lanc_igazitas_modban_fut(ValtasForrasa mod)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _szabaly.Dont(RegresszioKiindulas(), _dwh203, mod, 0));
    }

    [Fact]
    public void Null_bemenetre_kivetel()
    {
        Assert.Throws<ArgumentNullException>(() => new EgyeztetesSzabaly(null!));
        Assert.Throws<ArgumentNullException>(() => _szabaly.Dont(null!, _dwh203, ValtasForrasa.Egyeztetes, 0));
        Assert.Throws<ArgumentNullException>(() => _szabaly.Dont([], null!, ValtasForrasa.Egyeztetes, 0));
        Assert.Throws<ArgumentNullException>(() => _szabaly.CsomagnevAlapjan(null!, CsomagnevEredmeny.Ismeri));
    }

    [Theory]
    [InlineData(FolyamatStatusz.Bizonytalan, CsomagnevEredmeny.Ismeri, FolyamatStatusz.Feltoltve)]
    [InlineData(FolyamatStatusz.Megszakadt, CsomagnevEredmeny.Ismeri, FolyamatStatusz.Feltoltve)]
    [InlineData(FolyamatStatusz.Bizonytalan, CsomagnevEredmeny.NemIsmeri, FolyamatStatusz.Elvetve)]
    public void BR58_BR57_BR55_csomagnev_szerinti_egyeztetes_valtasa(int regi, CsomagnevEredmeny eredmeny, int uj)
    {
        var kuldes = K(5, 2026, 12, 10, 2026, 12, 11, regi, "c5");

        var valtas = _szabaly.CsomagnevAlapjan(kuldes, eredmeny, "nyers valasz", kuldesFeladatId: 9);

        Assert.NotNull(valtas);
        Assert.Equal((5, (int?)regi, uj, ValtasForrasa.Egyeztetes, 9), (valtas.KuldesLogId, valtas.RegiStatusz, valtas.UjStatusz, valtas.Forras, valtas.KuldesFeladatId));
        Assert.EndsWith("nyers valasz", valtas.Uzenet, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(FolyamatStatusz.Megszakadt, CsomagnevEredmeny.NemIsmeri)]
    [InlineData(FolyamatStatusz.Megszakadt, CsomagnevEredmeny.NemElerheto)]
    [InlineData(FolyamatStatusz.Bizonytalan, CsomagnevEredmeny.NemElerheto)]
    public void BR55_BR58_csomagnev_szerinti_egyeztetes_allapota_marad(int regi, CsomagnevEredmeny eredmeny)
    {
        Assert.Null(_szabaly.CsomagnevAlapjan(K(5, 2026, 12, 10, 2026, 12, 11, regi, "c5"), eredmeny));
    }

    [Fact]
    public void BR58_csomagnev_szerinti_egyeztetes_uzenete_DWH_valasz_nelkul()
    {
        var valtas = _szabaly.CsomagnevAlapjan(
            K(5, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.Bizonytalan, "c5"),
            CsomagnevEredmeny.Ismeri);

        Assert.Equal("A DWH ismeri a csomagnevet (BR-58).", valtas?.Uzenet);
    }

    [Theory]
    [InlineData(FolyamatStatusz.SikertelenFeltoltes)]
    [InlineData(FolyamatStatusz.KuldesInditasa)]
    [InlineData(FolyamatStatusz.Sikeres)]
    public void BR58_csomagnev_szerinti_egyeztetes_csak_903_vagy_901_kuldesre(int regi)
    {
        Assert.Throws<ArgumentException>(() =>
            _szabaly.CsomagnevAlapjan(K(5, 2026, 12, 10, 2026, 12, 11, regi, "c5"), CsomagnevEredmeny.Ismeri));
    }

    // A 2026-12-14-i állapot a 10146 előtt: 10144 timeout után 60, a rá épülő 10145-öt a DWH 203/210-zel utasította el.
    private static KuldesAllapot[] RegresszioKiindulas() =>
    [
        K(10143, 2026, 12, 8, 2026, 12, 9, FolyamatStatusz.Sikeres, "c10143", "735638_20261210_1"),
        K(10144, 2026, 12, 10, 2026, 12, 11, FolyamatStatusz.SikertelenFeltoltes, "c10144"),
        K(10145, 2026, 12, 10, 2026, 12, 12, FolyamatStatusz.CsomagHibas, "c10145", "735638_20261213_2"),
    ];

    private static KuldesiIdoszak Idoszak(int ev1, int ho1, int nap1, int ev2, int ho2, int nap2) =>
        new(new DateOnly(ev1, ho1, nap1), new DateOnly(ev2, ho2, nap2));

    private static KuldesAllapot K(
        int id,
        int ev1,
        int ho1,
        int nap1,
        int ev2,
        int ho2,
        int nap2,
        int statusz,
        string? checksum,
        string? uzenetAzonosito = null) =>
        new(id, Idoszak(ev1, ho1, nap1, ev2, ho2, nap2), statusz, checksum, uzenetAzonosito);
}

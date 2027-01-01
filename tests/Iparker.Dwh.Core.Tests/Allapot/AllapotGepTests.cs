using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Tests.Idoszak;

namespace Iparker.Dwh.Core.Tests.Allapot;

/// <summary>
/// Az állapotgép (SPEC 6.9, BR-52, BR-53, BR-55, BR-59, BR-59d, FR-15). Az elvárt átmenetek itt kézzel vannak
/// felsorolva, nem a termelő kódból: a teszt minden más (régi, új, forrás) hármasra kivételt vár.
/// </summary>
public sealed class AllapotGepTests
{
    private static readonly DateTimeOffset _most = new(2026, 12, 24, 10, 21, 0, TimeSpan.Zero);

    // A DWH-státuszból eredő hibás állapotok mintái: katalóguskódok, SSIS-kódok, 999 és a DWH által adott 60 (BR-50a).
    private static readonly int[] _dwhHibasMintak = [10, 13, 22, 54, 59, 61, 200, 203, 206, 210, 999, 60];

    // Lezárt, nem sikeres vagy egyeztetésre váró állapotok (BR-59d).
    private static readonly int[] _lezartNemSikeresMintak = [60, 10, 13, 22, 54, 59, 61, 200, 203, 206, 210, 999, 901, 902, 903];

    // A tiltott átmenetek keresésének állapothalmaza: minden osztály, a régi kódok és a határok.
    private static readonly int?[] _allapotok =
        [null, 0, 1, 2, 3, 4, 5, 6, 10, 13, 22, 50, 54, 59, 60, 61, 200, 203, 206, 210, 901, 902, 903, 999];

    private static readonly HashSet<(int? Regi, int Uj, ValtasForrasa Forras)> _megengedettek = ElvartAtmenetek();

    private readonly AllapotGep _gep = new(new RogzitettIdo(_most));

    public static TheoryData<int?, int, ValtasForrasa> MegengedettAtmenetek()
    {
        var adat = new TheoryData<int?, int, ValtasForrasa>();
        foreach (var (regi, uj, forras) in _megengedettek.OrderBy(a => a.Forras).ThenBy(a => a.Regi).ThenBy(a => a.Uj))
        {
            adat.Add(regi, uj, forras);
        }

        return adat;
    }

    public static TheoryData<int?, int, ValtasForrasa> TiltottAtmenetek()
    {
        var adat = new TheoryData<int?, int, ValtasForrasa>();
        foreach (var forras in Enum.GetValues<ValtasForrasa>())
        {
            foreach (var regi in _allapotok)
            {
                foreach (var uj in _allapotok.OfType<int>())
                {
                    if (regi != uj && !_megengedettek.Contains((regi, uj, forras)))
                    {
                        adat.Add(regi, uj, forras);
                    }
                }
            }
        }

        return adat;
    }

    [Theory]
    [MemberData(nameof(MegengedettAtmenetek))]
    public void BR52_BR53_megengedett_atmenet_esemenyt_ad(int? regi, int uj, ValtasForrasa forras)
    {
        var valtas = _gep.Valt(4711, regi, uj, forras, "megjegyzés", 12);

        Assert.NotNull(valtas);
        Assert.Equal(new AllapotValtas(4711, regi, uj, _most, forras, "megjegyzés", 12), valtas);
        Assert.True(AllapotGep.Megengedett(regi, uj, forras));
    }

    [Theory]
    [MemberData(nameof(TiltottAtmenetek))]
    public void BR53_minden_mas_atmenet_kivetelt_dob(int? regi, int uj, ValtasForrasa forras)
    {
        var kivetel = Assert.Throws<TiltottAllapotValtasException>(() => _gep.Valt(4711, regi, uj, forras));

        Assert.Equal(regi, kivetel.RegiStatusz);
        Assert.Equal(uj, kivetel.UjStatusz);
        Assert.Equal(forras, kivetel.Forras);
        Assert.False(AllapotGep.Megengedett(regi, uj, forras));
    }

    [Fact]
    public void BR53_a_kivetel_uzenete_tartalmazza_az_atmenetet()
    {
        var kivetel = Assert.Throws<TiltottAllapotValtasException>(
            () => _gep.Valt(1, null, FolyamatStatusz.Sikeres, ValtasForrasa.Kuldes));

        Assert.Equal("Tiltott állapotváltás (BR-53): ∅ → 50, forrás: Kuldes.", kivetel.Message);
    }

    [Theory]
    [InlineData(FolyamatStatusz.Feldolgozas, ValtasForrasa.StatuszLekerdezes)]
    [InlineData(FolyamatStatusz.Feltoltve, ValtasForrasa.StatuszLekerdezes)]
    [InlineData(FolyamatStatusz.Megszakadt, ValtasForrasa.Egyeztetes)]
    [InlineData(FolyamatStatusz.Elvetve, ValtasForrasa.LancIgazitas)]
    [InlineData(FolyamatStatusz.Sikeres, ValtasForrasa.Kuldes)]
    public void Azonos_allapot_nem_valtas_es_nincs_esemeny(int allapot, ValtasForrasa forras)
    {
        // Pl. az esti státuszlekérdezés ismét 0-t ad (döntés 2026-12-24, T-1.10).
        Assert.Null(_gep.Valt(1, allapot, allapot, forras));
        Assert.False(AllapotGep.Megengedett(allapot, allapot, forras));
    }

    [Theory]
    [InlineData(FolyamatStatusz.RegiStatuszHibaval)]
    [InlineData(FolyamatStatusz.RegiHibaLekerdezve)]
    public void A_regi_4_es_5_kodot_uj_kod_nem_irja_es_belole_nincs_atmenet(int regiKod)
    {
        foreach (var forras in Enum.GetValues<ValtasForrasa>())
        {
            Assert.Throws<TiltottAllapotValtasException>(() => _gep.Valt(1, regiKod, regiKod, forras));
            Assert.Throws<TiltottAllapotValtasException>(() => _gep.Valt(1, FolyamatStatusz.Feldolgozas, regiKod, forras));
            Assert.Throws<TiltottAllapotValtasException>(() => _gep.Valt(1, regiKod, FolyamatStatusz.Sikeres, forras));
        }
    }

    [Theory]
    [InlineData(7)]
    [InlineData(-1)]
    [InlineData(62)]
    [InlineData(100)]
    [InlineData(207)]
    [InlineData(904)]
    public void Ismeretlen_kod_programhiba(int kod)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _gep.Valt(1, FolyamatStatusz.Feltoltve, kod, ValtasForrasa.StatuszLekerdezes));
        Assert.Throws<ArgumentOutOfRangeException>(() => _gep.Valt(1, kod, FolyamatStatusz.Sikeres, ValtasForrasa.LancIgazitas));
        Assert.False(AllapotGep.Megengedett(kod, FolyamatStatusz.Sikeres, ValtasForrasa.LancIgazitas));
    }

    [Fact]
    public void BR59c_regresszios_eset_atmenetei_megengedettek()
    {
        // 10144: feltöltési timeout → (régi kliens: 60) → a DWH 203-as üzenete igazolja → 50.
        // 10145: a rá épülő küldés 203/210 → 902 (BR-59c). A döntéslogika a T-1.12-ben.
        Assert.NotNull(_gep.Valt(10144, FolyamatStatusz.SikertelenFeltoltes, FolyamatStatusz.Sikeres, ValtasForrasa.Egyeztetes));
        Assert.NotNull(_gep.Valt(10144, FolyamatStatusz.Bizonytalan, FolyamatStatusz.Sikeres, ValtasForrasa.Egyeztetes));
        Assert.NotNull(_gep.Valt(10145, FolyamatStatusz.CsomagHibas, FolyamatStatusz.Elvetve, ValtasForrasa.Egyeztetes));
        Assert.NotNull(_gep.Valt(10145, FolyamatStatusz.HibasIdoIntervallum, FolyamatStatusz.Elvetve, ValtasForrasa.Egyeztetes));

        // Ugyanez kézi lánc-igazítással (FR-21, BR-59d).
        Assert.NotNull(_gep.Valt(10144, FolyamatStatusz.SikertelenFeltoltes, FolyamatStatusz.Sikeres, ValtasForrasa.LancIgazitas));
        Assert.NotNull(_gep.Valt(10145, FolyamatStatusz.CsomagHibas, FolyamatStatusz.Elvetve, ValtasForrasa.LancIgazitas));
    }

    [Fact]
    public void BR57_feltoltesi_timeout_903_nem_60()
    {
        // Mindkettő megengedett a feltöltésből; a 903 a 6.9a szerinti egyeztetésre vár, a 60 lezárt.
        Assert.NotNull(_gep.Valt(1, FolyamatStatusz.KuldesInditasa, FolyamatStatusz.Bizonytalan, ValtasForrasa.Kuldes));
        Assert.Equal(StatuszOsztaly.Egyeztetesre, FolyamatStatusz.Osztaly(FolyamatStatusz.Bizonytalan));

        // A 903-ból nem lehet közvetlenül 60: a kimenetel csak egyeztetéssel dől el.
        Assert.Throws<TiltottAllapotValtasException>(
            () => _gep.Valt(1, FolyamatStatusz.Bizonytalan, FolyamatStatusz.SikertelenFeltoltes, ValtasForrasa.Kuldes));
    }

    [Fact]
    public void BR59d_futo_vagy_fuggo_kuldes_nem_igazithato()
    {
        foreach (var kod in new[] { 1, 2, 3, 0 })
        {
            Assert.Throws<TiltottAllapotValtasException>(() => _gep.Valt(1, kod, FolyamatStatusz.Sikeres, ValtasForrasa.LancIgazitas));
            Assert.Throws<TiltottAllapotValtasException>(() => _gep.Valt(1, kod, FolyamatStatusz.Elvetve, ValtasForrasa.LancIgazitas));
        }
    }

    [Fact]
    public void BR52_az_esemeny_uzenete_a_forrassal_kezdodik_es_legfeljebb_2000_karakter()
    {
        var rovid = _gep.Valt(1, FolyamatStatusz.Feltoltve, FolyamatStatusz.Ismeretlen, ValtasForrasa.StatuszLekerdezes, "ISMERETLEN STATUSZ");
        var ures = _gep.Valt(1, FolyamatStatusz.Megszakadt, FolyamatStatusz.Elvetve, ValtasForrasa.AdminLezaras);
        var hosszu = _gep.Valt(1, FolyamatStatusz.Feltoltve, FolyamatStatusz.CsomagHibas, ValtasForrasa.StatuszLekerdezes, new string('x', 3000));

        Assert.Equal("[StatuszLekerdezes] ISMERETLEN STATUSZ", rovid!.EsemenyUzenet);
        Assert.Equal("[AdminLezaras]", ures!.EsemenyUzenet);
        Assert.Equal(AllapotValtas.UzenetMaxHossz, hosszu!.EsemenyUzenet.Length);
        Assert.StartsWith("[StatuszLekerdezes] xxx", hosszu.EsemenyUzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void Az_idoforras_kotelezo()
    {
        Assert.Throws<ArgumentNullException>(() => new AllapotGep(null!));
    }

    private static HashSet<(int? Regi, int Uj, ValtasForrasa Forras)> ElvartAtmenetek()
    {
        var k = ValtasForrasa.Kuldes;
        var s = ValtasForrasa.StatuszLekerdezes;
        var e = ValtasForrasa.Egyeztetes;
        HashSet<(int?, int, ValtasForrasa)> lista =
        [
            // 6.9 ábra: előkészítés, feltöltés; 2 → 901 a BR-60b szerint.
            (null, 1, k), (1, 2, k), (1, 60, k), (2, 3, k), (2, 60, k), (2, 903, k), (2, 901, k),

            // BR-55
            (1, 901, ValtasForrasa.MegszakadtFelismeres), (2, 901, ValtasForrasa.MegszakadtFelismeres),

            // 6.9 ábra: státusz
            (3, 0, s), (3, 50, s), (3, 6, s), (0, 50, s), (0, 6, s),

            // 6.9 ábra: 903; BR-55: 901 → 3; BR-59: 60 / 901 → 50, 203 / 210 → 902
            (903, 3, e), (903, 50, e), (903, 902, e), (901, 3, e), (901, 50, e), (60, 50, e), (203, 902, e), (210, 902, e),

            // FR-15
            (901, 902, ValtasForrasa.AdminLezaras),
        ];

        foreach (var hibas in _dwhHibasMintak)
        {
            lista.Add((3, hibas, s));
            lista.Add((0, hibas, s));
        }

        foreach (var regi in _lezartNemSikeresMintak)
        {
            lista.Add((regi, 50, ValtasForrasa.LancIgazitas));
            if (regi != 902)
            {
                lista.Add((regi, 902, ValtasForrasa.LancIgazitas));
            }
        }

        return lista;
    }
}

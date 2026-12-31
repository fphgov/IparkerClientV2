using Iparker.Dwh.Core.Utemezes;

namespace Iparker.Dwh.Core.Tests.Utemezes;

/// <summary>
/// Az ütemterv időpontjai Europe/Budapest szerint (FR-01, FR-03, D-12, SPEC 9.4/1, 0.19): napváltás, nyári időszámítás,
/// az induláskori pótlás alapja (<see cref="Utemterv.MaiElmult"/>) és a hibás cron kifejezés.
/// </summary>
/// <remarks>2027-ben a váltás március 28-án (02:00 CET → 03:00 CEST) és október 31-én (03:00 CEST → 02:00 CET) van.</remarks>
public sealed class UtemtervTests
{
    private const string NapiKuldes = "30 1 * * *";
    private const string StatuszLekerdezes = "0 20 * * *";

    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Fact]
    public void FR01_a_napi_kuldes_01_30_kor_esedekes_budapesti_ido_szerint()
    {
        var terv = Utemterv.Letrehoz(NapiKuldes, Budapest);

        var kovetkezo = terv.Kovetkezo(Bp(2026, 12, 31, 1, 0, 1));

        Assert.Equal(Bp(2026, 12, 31, 1, 30, 1), kovetkezo);
        Assert.Equal(new DateTimeOffset(2026, 12, 31, 0, 30, 0, TimeSpan.Zero), kovetkezo);
    }

    [Fact]
    public void FR03_az_esti_statuszlekerdezes_20_00_kor_esedekes()
    {
        var terv = Utemterv.Letrehoz(StatuszLekerdezes, Budapest);

        Assert.Equal(Bp(2026, 12, 31, 20, 0, 1), terv.Kovetkezo(Bp(2026, 12, 31, 1, 30, 1)));
    }

    [Fact]
    public void D12_napvaltas_az_esedekes_idopont_utan_a_kovetkezo_napi_jon_az_aznapi_nem_ismetlodik()
    {
        var terv = Utemterv.Letrehoz(NapiKuldes, Budapest);

        var kovetkezo = terv.Kovetkezo(Bp(2026, 12, 31, 1, 30, 1));

        Assert.Equal(Bp(2027, 1, 1, 1, 30, 1), kovetkezo);
        Assert.Equal(new DateOnly(2027, 1, 1), terv.Nap(kovetkezo!.Value));
    }

    [Fact]
    public void D12_tavaszi_valtas_utan_az_01_30_mar_nyari_idoben_van_es_a_nap_a_budapesti()
    {
        var terv = Utemterv.Letrehoz(NapiKuldes, Budapest);

        Assert.Equal(Bp(2027, 3, 28, 1, 30, 1), terv.Kovetkezo(Bp(2027, 3, 28, 0, 0, 1)));
        var hetfo = terv.Kovetkezo(Bp(2027, 3, 28, 1, 30, 1))!.Value;

        // 2027-03-28 23:30 UTC: UTC szerint még vasárnap, Budapesten már hétfő 01:30.
        Assert.Equal(new DateTimeOffset(2027, 3, 28, 23, 30, 0, TimeSpan.Zero), hetfo);
        Assert.Equal(new DateOnly(2027, 3, 29), terv.Nap(hetfo));
    }

    [Fact]
    public void D12_tavaszi_valtaskor_a_nem_letezo_02_30_az_atallas_pillanatara_esik_es_egyszer_fut()
    {
        var terv = Utemterv.Letrehoz("30 2 * * *", Budapest);

        var aznap = Idopontok(terv, Bp(2027, 3, 28, 0, 0, 1), Bp(2027, 3, 29, 0, 0, 2));

        // 03:00 CEST = 01:00 UTC, az átállás pillanata.
        Assert.Equal([new DateTimeOffset(2027, 3, 28, 1, 0, 0, TimeSpan.Zero)], aznap);
    }

    [Fact]
    public void D12_oszi_valtaskor_a_ketszer_elofordulo_02_30_egyszer_fut()
    {
        var terv = Utemterv.Letrehoz("30 2 * * *", Budapest);

        var aznap = Idopontok(terv, Bp(2027, 10, 31, 0, 0, 2), Bp(2027, 11, 1, 0, 0, 1));

        // Az első 02:30 (CEST, 00:30 UTC); a második (CET, 01:30 UTC) nem.
        Assert.Equal([new DateTimeOffset(2027, 10, 31, 0, 30, 0, TimeSpan.Zero)], aznap);
    }

    [Fact]
    public void D12_oszi_valtas_napjan_az_01_30_egyszer_fut_utana_teli_idoben()
    {
        var terv = Utemterv.Letrehoz(NapiKuldes, Budapest);

        var aznap = Idopontok(terv, Bp(2027, 10, 31, 0, 0, 2), Bp(2027, 11, 2, 0, 0, 1));

        Assert.Equal([Bp(2027, 10, 31, 1, 30, 2), Bp(2027, 11, 1, 1, 30, 1)], aznap);
    }

    [Fact]
    public void Utemezes_019_a_mai_mar_elmult_idopont_a_potlas_alapja()
    {
        var terv = Utemterv.Letrehoz(NapiKuldes, Budapest);

        Assert.Equal(Bp(2026, 12, 31, 1, 30, 1), terv.MaiElmult(Bp(2026, 12, 31, 3, 0, 1)));
        Assert.Equal(Bp(2026, 12, 31, 1, 30, 1), terv.MaiElmult(Bp(2026, 12, 31, 23, 59, 1)));
    }

    [Fact]
    public void Utemezes_019_az_esedekes_pillanatban_mar_elmultnak_szamit()
    {
        var terv = Utemterv.Letrehoz(NapiKuldes, Budapest);

        Assert.Equal(Bp(2026, 12, 31, 1, 30, 1), terv.MaiElmult(Bp(2026, 12, 31, 1, 30, 1)));
    }

    [Fact]
    public void Utemezes_019_ha_ma_meg_nem_volt_idopont_nincs_potlas_a_tegnapi_sem_szamit()
    {
        var napi = Utemterv.Letrehoz(NapiKuldes, Budapest);
        var esti = Utemterv.Letrehoz(StatuszLekerdezes, Budapest);

        Assert.Null(napi.MaiElmult(Bp(2026, 12, 31, 1, 29, 1)));
        Assert.Null(esti.MaiElmult(Bp(2026, 12, 31, 1, 0, 1)));
        Assert.Null(napi.MaiElmult(Bp(2027, 1, 1, 0, 0, 1)));
    }

    [Fact]
    public void Utemezes_019_a_mai_nap_a_budapesti_ejfeltol_szamit_nem_az_UTC_ejfeltol()
    {
        var terv = Utemterv.Letrehoz("30 0 * * *", Budapest);

        // 2027-01-01 00:45 Budapest = 2026-12-31 23:45 UTC: a mai 00:30 már elmúlt, bár UTC szerint még tegnap van.
        Assert.Equal(Bp(2027, 1, 1, 0, 30, 1), terv.MaiElmult(Bp(2027, 1, 1, 0, 45, 1)));
    }

    [Fact]
    public void Utemezes_019_a_nap_kezdete_ha_az_ejfel_nem_letezik_a_nap_elso_letezo_pillanata()
    {
        var terv = Utemterv.Letrehoz("0 6 * * *", EjfeliValtasuZona());

        // Április 1-jén 00:00 → 01:00 (az éjfél nem létezik), a nap még így is tartalmazza a 06:00-t (+01:00).
        var elmult = terv.MaiElmult(new DateTimeOffset(2027, 4, 1, 12, 0, 0, TimeSpan.FromHours(1)));

        Assert.Equal(new DateTimeOffset(2027, 4, 1, 6, 0, 0, TimeSpan.FromHours(1)), elmult);
    }

    [Fact]
    public void Utemezes_019_a_nap_kezdete_ketertelmu_ejfelnel_a_korabbi_pillanat()
    {
        var zona = EjfeliValtasuZona();
        var terv = Utemterv.Letrehoz("15 0 * * *", zona);

        // Október 1-jén 01:00 → 00:00 (a 00:00–01:00 kétszer van): az első 00:15 (+01:00) is a naphoz tartozik.
        var elmult = terv.MaiElmult(new DateTimeOffset(2027, 10, 1, 12, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateTimeOffset(2027, 10, 1, 0, 15, 0, TimeSpan.FromHours(1)), elmult);
    }

    [Theory]
    [InlineData("30 1 * * *")]
    [InlineData(" 0 20 * * * ")]
    [InlineData("*/15 * * * 1-5")]
    public void SPEC10_ervenyes_otmezos_cron_kifejezes(string cron)
    {
        Assert.True(Utemterv.Ervenyes(cron));
        Assert.NotNull(Utemterv.Letrehoz(cron, Budapest));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("30 1 * *")]
    [InlineData("0 30 1 * * *")]
    [InlineData("61 1 * * *")]
    [InlineData("este nyolckor")]
    public void SPEC10_hibas_cron_kifejezes_elutasitva(string? cron)
    {
        Assert.False(Utemterv.Ervenyes(cron));
        Assert.Throws<ArgumentException>(() => Utemterv.Letrehoz(cron!, Budapest));
    }

    [Fact]
    public void Az_idozona_kotelezo_es_az_utemterv_megorzi()
    {
        Assert.Throws<ArgumentNullException>(() => Utemterv.Letrehoz(NapiKuldes, null!));
        Assert.Equal(Budapest.Id, Utemterv.Letrehoz(NapiKuldes, Budapest).Zona.Id);
    }

    [Fact]
    public void Nincs_tobb_idopont_eseten_null()
    {
        // Február 30. soha nincs.
        var terv = Utemterv.Letrehoz("0 0 30 2 *", Budapest);

        Assert.Null(terv.Kovetkezo(Bp(2026, 12, 31, 0, 0, 1)));
    }

    // Budapesti helyi idő a megadott (téli +1, nyári +2) eltolással.
    private static DateTimeOffset Bp(int ev, int ho, int nap, int ora, int perc, int eltolas) =>
        new(ev, ho, nap, ora, perc, 0, TimeSpan.FromHours(eltolas));

    private static List<DateTimeOffset> Idopontok(Utemterv terv, DateTimeOffset tol, DateTimeOffset ig)
    {
        var lista = new List<DateTimeOffset>();
        var kovetkezo = terv.Kovetkezo(tol.AddTicks(-1));
        while (kovetkezo is { } k && k < ig)
        {
            lista.Add(k);
            kovetkezo = terv.Kovetkezo(k);
        }

        return lista;
    }

    // Szintetikus zóna éjféli váltással (UTC+0, nyáron +1): április 1-jén 00:00 → 01:00, október 1-jén 01:00 → 00:00.
    private static TimeZoneInfo EjfeliValtasuZona()
    {
        var kezdet = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), 4, 1);
        var veg = TimeZoneInfo.TransitionTime.CreateFixedDateRule(new DateTime(1, 1, 1, 1, 0, 0, DateTimeKind.Unspecified), 10, 1);
        var szabaly = TimeZoneInfo.AdjustmentRule.CreateAdjustmentRule(
            new DateTime(2000, 1, 1, 0, 0, 0, DateTimeKind.Unspecified), new DateTime(2100, 12, 31, 0, 0, 0, DateTimeKind.Unspecified), TimeSpan.FromHours(1), kezdet, veg);
        return TimeZoneInfo.CreateCustomTimeZone("Teszt/EjfeliValtas", TimeSpan.Zero, "Teszt", "Teszt", "Teszt nyári", [szabaly]);
    }
}

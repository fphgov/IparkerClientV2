using System.Globalization;
using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Tests.Idoszak;

/// <summary>
/// Az üzleti nap Europe/Budapest szerint (BR-10, BR-15, NFR-20), a nyári időszámítás váltásainál is.
/// </summary>
/// <remarks>2026-ban a váltás március 29-én (02:00 CET → 03:00 CEST) és október 25-én (03:00 CEST → 02:00 CET) van.</remarks>
public sealed class UzletiNapTests
{
    private static TimeZoneInfo Budapest => TimeZoneInfo.FindSystemTimeZoneById("Europe/Budapest");

    [Theory]

    // Téli idő (UTC+1): a helyi éjfél UTC szerint még az előző nap.
    [InlineData("2026-01-14T22:59:59Z", "2026-01-13")]
    [InlineData("2026-01-14T23:00:00Z", "2026-01-14")]

    // Nyári idő (UTC+2): 22:00 UTC már helyi éjfél.
    [InlineData("2026-07-14T21:59:59Z", "2026-07-13")]
    [InlineData("2026-07-14T22:00:00Z", "2026-07-14")]

    // A napi küldés ideje (01:30 helyi idő).
    [InlineData("2026-07-15T23:30:00Z", "2026-07-15")]
    public void BR10_a_tegnap_a_budapesti_nap_szerint_szamol(string utc, string vartTegnap)
    {
        Assert.Equal(Nap(vartTegnap), UzletiNap.Tegnap(Ido(utc), Budapest));
    }

    [Theory]

    // Tavaszi váltás napja (23 órás nap): éjfél még CET, a nap vége már CEST.
    [InlineData("2026-03-28T22:59:59Z", "2026-03-27")]
    [InlineData("2026-03-28T23:00:00Z", "2026-03-28")]
    [InlineData("2026-03-29T00:30:00Z", "2026-03-28")]
    [InlineData("2026-03-29T01:00:00Z", "2026-03-28")]
    [InlineData("2026-03-29T21:59:59Z", "2026-03-28")]
    [InlineData("2026-03-29T22:00:00Z", "2026-03-29")]

    // Őszi váltás napja (25 órás nap): a 02:00–03:00 óra kétszer van, mindkétszer ugyanaz a nap.
    [InlineData("2026-10-24T21:59:59Z", "2026-10-23")]
    [InlineData("2026-10-24T22:00:00Z", "2026-10-24")]
    [InlineData("2026-10-25T00:30:00Z", "2026-10-24")]
    [InlineData("2026-10-25T01:30:00Z", "2026-10-24")]
    [InlineData("2026-10-25T22:59:59Z", "2026-10-24")]
    [InlineData("2026-10-25T23:00:00Z", "2026-10-25")]
    public void BR10_NFR20_a_nyari_idoszamitas_valtasanal_is_a_helyi_nap_szamit(string utc, string vartTegnap)
    {
        Assert.Equal(Nap(vartTegnap), UzletiNap.Tegnap(Ido(utc), Budapest));
    }

    [Theory]
    [InlineData("2026-12-31T23:00:00Z", "2026-12-31")]
    [InlineData("2027-02-28T23:30:00Z", "2027-02-28")]
    [InlineData("2028-02-29T23:30:00Z", "2028-02-29")]
    public void BR10_ev_es_honapfordulon_a_tegnap_az_elozo_honap_utolso_napja(string utc, string vartTegnap)
    {
        Assert.Equal(Nap(vartTegnap), UzletiNap.Tegnap(Ido(utc), Budapest));
    }

    [Fact]
    public void NFR20_a_ma_es_a_tegnap_egy_nap_kulonbseg()
    {
        var ido = Ido("2026-12-24T09:00:00Z");

        Assert.Equal(Nap("2026-12-24"), UzletiNap.Ma(ido, Budapest));
        Assert.Equal(Nap("2026-12-23"), UzletiNap.Tegnap(ido, Budapest));
    }

    [Fact]
    public void NFR20_a_helyi_ido_eltolasa_nem_szamit_csak_az_idopont()
    {
        // Ugyanaz az időpont UTC-ben és +02:00 eltolással megadva ugyanazt a napot adja.
        Assert.Equal(
            UzletiNap.Tegnap(Ido("2026-03-28T23:00:00Z"), Budapest),
            UzletiNap.Tegnap(Ido("2026-03-29T01:00:00+02:00"), Budapest));
    }

    [Theory]
    [InlineData("2026-01-14T23:30:00Z", "2026-01-15 00:30:00")]
    [InlineData("2026-07-14T22:30:00Z", "2026-07-15 00:30:00")]
    [InlineData("2026-03-29T01:00:00Z", "2026-03-29 03:00:00")]
    [InlineData("2026-10-25T00:30:00Z", "2026-10-25 02:30:00")]
    [InlineData("2026-10-25T01:30:00Z", "2026-10-25 02:30:00")]
    [InlineData("2026-12-25T17:00:00+02:00", "2026-12-25 16:00:00")]
    public void SPEC8_a_DB_idobelyeg_budapesti_helyi_ido_idozona_jeloles_nelkul(string idopont, string vartHelyi)
    {
        var helyi = UzletiNap.HelyiIdopont(DateTimeOffset.Parse(idopont, CultureInfo.InvariantCulture, DateTimeStyles.None), Budapest);

        Assert.Equal(DateTime.ParseExact(vartHelyi, "yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture), helyi);
        Assert.Equal(DateTimeKind.Unspecified, helyi.Kind);
    }

    [Fact]
    public void Hianyzo_parameter_kivetelt_dob()
    {
        Assert.Throws<ArgumentNullException>(() => UzletiNap.HelyiIdopont(DateTimeOffset.UnixEpoch, null!));
        Assert.Throws<ArgumentNullException>(() => UzletiNap.Tegnap(null!, Budapest));
        Assert.Throws<ArgumentNullException>(() => UzletiNap.Tegnap(Ido("2026-12-24T09:00:00Z"), null!));
    }

    private static RogzitettIdo Ido(string idopont) =>
        new(DateTimeOffset.Parse(idopont, CultureInfo.InvariantCulture, DateTimeStyles.None));

    private static DateOnly Nap(string nap) => DateOnly.ParseExact(nap, "yyyy-MM-dd", CultureInfo.InvariantCulture);
}

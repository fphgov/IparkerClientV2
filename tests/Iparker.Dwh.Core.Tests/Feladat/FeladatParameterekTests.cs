using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Tests.Feladat;

/// <summary>
/// A <c>Parameterek</c> JSON beolvasása (8.2, rendszerterv „Integrációs szerződés”): a mezőnevek a <see cref="FeladatKeres"/>
/// tagjai, a dátum <c>yyyy-MM-dd</c>, a forrás az enum neve; minden eltérés <see cref="FeladatHibaOka.HibasParameterek"/>.
/// </summary>
public sealed class FeladatParameterekTests
{
    private static readonly System.Text.Json.JsonSerializerOptions _szigoru = new() { Converters = { new SzigoruEnumKonverter<IntervallumForrasa>() } };

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("null")]
    [InlineData("{}")]
    public void FR19_ures_parameter_nincs_parameter(string? json)
    {
        Assert.True(FeladatParameterek.Beolvas(json, out var ertekek));
        Assert.Equal(FeladatParameterErtekek.Ures, ertekek);
    }

    [Fact]
    public void FR19_minden_mezo_beolvashato()
    {
        const string json = """{"KuldesLogId":10145,"Tol":"2026-12-01","Ig":"2026-12-31","DwhForras":"Hibauzenet203","ElonezetFeladatId":77}""";

        Assert.True(FeladatParameterek.Beolvas(json, out var ertekek));
        Assert.Equal(
            new FeladatParameterErtekek(10145, new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 31), IntervallumForrasa.Hibauzenet203, 77),
            ertekek);
    }

    [Theory]

    // Formai hiba.
    [InlineData("{")]
    [InlineData("[1]")]
    [InlineData("42")]

    // Ismeretlen mező: a szerződés eltérése (pl. elírás, régi név).
    [InlineData("""{"Tablak":["Szhely"]}""")]
    [InlineData("""{"kuldesLogId":1}""")]

    // Rossz típus vagy formátum.
    [InlineData("""{"KuldesLogId":"1"}""")]
    [InlineData("""{"KuldesLogId":1.5}""")]
    [InlineData("""{"Tol":"2026.12.01"}""")]
    [InlineData("""{"Tol":"2026-12-01T00:00:00"}""")]
    [InlineData("""{"DwhForras":"Ismeretlen"}""")]
    [InlineData("""{"DwhForras":0}""")]
    [InlineData("""{"DwhForras":"0"}""")]
    [InlineData("""{"DwhForras":"hibauzenet203"}""")]

    // Ismételt mező.
    [InlineData("""{"KuldesLogId":1,"KuldesLogId":2}""")]
    public void FR19_a_szerzodestol_eltero_JSON_hibas(string json)
    {
        Assert.False(FeladatParameterek.Beolvas(json, out var ertekek));
        Assert.Equal(FeladatParameterErtekek.Ures, ertekek);
    }

    [Fact]
    public void A_szigoru_enum_konverter_a_tag_nevet_irja()
    {
        Assert.Equal("\"SupportKozles\"", System.Text.Json.JsonSerializer.Serialize(IntervallumForrasa.SupportKozles, _szigoru));
    }

    [Fact]
    public void FR19_a_kivett_sorbol_keres_lesz()
    {
        var feladat = new KivettFeladat(5, "DryRun", "Kezi", 3, """{"Tol":"2026-12-01","Ig":"2026-12-02"}""", "próba", default);

        var keres = FeladatParameterek.Keres(feladat);

        Assert.Equal(
            new FeladatKeres(FeladatTipus.DryRun, FeladatForras.Kezi, 3, "próba", Tol: new DateOnly(2026, 12, 1), Ig: new DateOnly(2026, 12, 2)),
            keres);
    }

    [Fact]
    public void FR19_hibas_parameternel_nincs_keres()
    {
        var feladat = new KivettFeladat(5, "DryRun", "Kezi", 3, "{", null, default);

        Assert.Null(FeladatParameterek.Keres(feladat));
    }

    [Theory]
    [InlineData("Ismeretlen", "Kezi")]
    [InlineData("dryrun", "Kezi")]
    [InlineData("DryRun", "kezi")]
    public void A_CHECK_kenyszeren_kivuli_tipus_vagy_forras_kivetel(string tipus, string forras)
    {
        Assert.Throws<ArgumentException>(() => FeladatParameterek.Keres(new KivettFeladat(5, tipus, forras, null, null, null, default)));
    }
}

using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>Sorrendezés a változás időpontja, majd az elsődleges kulcs szerint (BR-08a).</summary>
public sealed class SorRendezoTests
{
    private const string Mod = ForrasLeiro.UtolsoModDatuma;

    private static readonly AllomanyLeiro _osszetett = new(
        "proba",
        new ForrasLeiro("Proba"),
        [
            OszlopLeiro.Db("uzlet_azon", DwhTipus.Azonosito, "UzletAzon", pk: true),
            OszlopLeiro.Db("kod", DwhTipus.Azonosito, "Kod", pk: true),
            OszlopLeiro.Db("nev", DwhTipus.Karakteres, "Nev"),
        ]);

    private static readonly DateTime _t1 = new(2026, 12, 22, 23, 59, 59, 997);
    private static readonly DateTime _t0 = new(2026, 12, 22, 0, 0, 0);

    [Fact]
    public void BR08a_rendezesi_oszlopok_a_delta_oszlop_majd_a_kulcs_db_oszlopai()
    {
        Assert.Equal([Mod, "UzletAzon", "Kod"], _osszetett.RendezesiOszlopok);
    }

    [Fact]
    public void BR08a_valtozas_idopontja_szerint_novekvo()
    {
        var rendezett = SorRendezo.Rendez(_osszetett, [S(_t1, 1, "a", "elso"), S(_t0, 2, "a", "masodik")]);

        Assert.Equal(["masodik", "elso"], Nevek(rendezett));
    }

    [Fact]
    public void BR08a_azonos_idopontnal_az_osszetett_kulcs_szerint()
    {
        var rendezett = SorRendezo.Rendez(
            _osszetett,
            [S(_t0, 2, "a", "2a"), S(_t0, 1, "b", "1b"), S(_t0, 10, "a", "10a"), S(_t0, 1, "a", "1a")]);

        // Az egész számok numerikusan (2 < 10), nem szövegként.
        Assert.Equal(["1a", "1b", "2a", "10a"], Nevek(rendezett));
    }

    [Fact]
    public void BR08a_szoveg_kulcs_ordinalisan_a_kollaciotol_fuggetlenul()
    {
        var rendezett = SorRendezo.Rendez(
            _osszetett,
            [S(_t0, 1, "a", "kis-a"), S(_t0, 1, "B", "nagy-B"), S(_t0, 1, "Á", "ekezetes-A")]);

        // Ordinális: 'B' (0x42) < 'a' (0x61) < 'Á' (0xC1).
        Assert.Equal(["nagy-B", "kis-a", "ekezetes-A"], Nevek(rendezett));
    }

    [Fact]
    public void BR08a_null_a_legkisebb()
    {
        var rendezett = SorRendezo.Rendez(
            _osszetett,
            [S(_t0, 1, "a", "ertek"), S(_t0, 1, DBNull.Value, "dbnull"), S(_t0, DBNull.Value, "a", "null-kulcs")]);

        Assert.Equal(["null-kulcs", "dbnull", "ertek"], Nevek(rendezett));
    }

    [Fact]
    public void BR08a_teljesen_azonos_kulcsnal_stabil()
    {
        var rendezett = SorRendezo.Rendez(
            _osszetett,
            [S(_t0, 1, "a", "elso"), S(_t0, 1, "a", "masodik"), S(_t0, 1, "a", "harmadik")]);

        Assert.Equal(["elso", "masodik", "harmadik"], Nevek(rendezett));
    }

    [Fact]
    public void BR08a_eltero_tipus_egy_oszlopban_kivetelt_dob()
    {
        var ex = Assert.Throws<MezoFormazasException>(
            () => SorRendezo.Rendez(_osszetett, [S(_t0, 1, "a", "x"), S(_t0, 1L, "a", "y")]));

        Assert.Contains("UzletAzon", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR08a_nem_osszehasonlithato_tipus_kivetelt_dob()
    {
        Assert.Throws<MezoFormazasException>(
            () => SorRendezo.Rendez(_osszetett, [S(_t0, new object(), "a", "x"), S(_t0, new object(), "a", "y")]));
    }

    [Fact]
    public void BR08a_hianyzo_rendezesi_oszlop_kivetelt_dob()
    {
        var sor = SorFormazoTests.Sor(("UzletAzon", 1), ("Kod", "a"), ("Nev", "x"));

        var ex = Assert.Throws<MezoFormazasException>(() => SorRendezo.Rendez(_osszetett, [sor]));

        Assert.Contains(Mod, ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Null_argumentum_kivetelt_dob()
    {
        Assert.Throws<ArgumentNullException>(() => SorRendezo.Rendez(null!, []));
        Assert.Throws<ArgumentNullException>(() => SorRendezo.Rendez(_osszetett, null!));
    }

    private static Dictionary<string, object?> S(DateTime mod, object? uzletAzon, object? kod, string nev) =>
        SorFormazoTests.Sor((Mod, mod), ("UzletAzon", uzletAzon), ("Kod", kod), ("Nev", nev));

    private static IEnumerable<object?> Nevek(IEnumerable<IReadOnlyDictionary<string, object?>> sorok) =>
        sorok.Select(s => s["Nev"]);
}

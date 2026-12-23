using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Formazas;

namespace Iparker.Dwh.Core.Tests.Formazas;

/// <summary>Sorformázás: fejléc, első öt oszlop, sor- és állományformátum (BR-07, 6.1).</summary>
public sealed class SorFormazoTests
{
    private static readonly FejreszErtekek _fejresz = new("szallas", new DateOnly(2026, 12, 1), new DateOnly(2026, 12, 22));

    private static readonly AllomanyLeiro _proba = new(
        "proba",
        new ForrasLeiro("Proba"),
        [
            OszlopLeiro.Db("azon", DwhTipus.Azonosito, "Azon", pk: true),
            OszlopLeiro.Db("nev", DwhTipus.Karakteres, "Nev"),
            OszlopLeiro.Db("datum", DwhTipus.Datum, "Datum"),
            OszlopLeiro.Allando("cim_azon", DwhTipus.Azonosito, "0"),
            OszlopLeiro.Ures("hrsz", DwhTipus.Karakteres),
        ]);

    public static TheoryData<string, string> Adatkorok => new()
    {
        { "szallas", "esemeny" },
        { "uzlet", "uzletkertevform" },
    };

    public static TheoryData<string, string> MindenAllomany()
    {
        var adat = new TheoryData<string, string>();
        foreach (var adatkor in AdatkorLeirok.Osszes)
        {
            foreach (var allomany in adatkor.Allomanyok)
            {
                adat.Add(adatkor.Kod, allomany.Nev);
            }
        }

        return adat;
    }

    public static Dictionary<string, object?> Sor(params (string Oszlop, object? Ertek)[] ertekek) =>
        ertekek.ToDictionary(e => e.Oszlop, e => e.Ertek, StringComparer.Ordinal);

    [Fact]
    public void BR07_fejlec_a_leiro_oszlopai_sorrendben_pipe_elvalasztoval()
    {
        Assert.Equal(
            "szr_azon|ak_azon|csomag_pir_azon|idoszak_tol|idoszak_ig|azon|nev|datum|cim_azon|hrsz",
            SorFormazo.Fejlec(_proba));
    }

    [Theory]
    [MemberData(nameof(Adatkorok))]
    public void Spec61_az_elso_ot_mezo_iparker_adatkor_pir_tol_ig(string adatkor, string allomany)
    {
        var leiro = AdatkorLeirok.Osszes.Single(a => a.Kod == adatkor).Allomany(allomany);
        var fejresz = new FejreszErtekek(adatkor, new DateOnly(2026, 1, 5), new DateOnly(2026, 12, 22));

        var sor = SorFormazo.Sor(leiro, fejresz, MintaSor(leiro, new DateTime(2026, 12, 22)));

        Assert.StartsWith($"iparker|{adatkor}|735638|2026-01-05|2026-12-22|", sor, StringComparison.Ordinal);
        Assert.StartsWith("szr_azon|ak_azon|csomag_pir_azon|idoszak_tol|idoszak_ig|", SorFormazo.Fejlec(leiro), StringComparison.Ordinal);
    }

    [Fact]
    public void BR07_sor_mezoi_a_mezoformazoval_ures_ertek_ket_szeparator_kozott_semmi()
    {
        var sor = SorFormazo.Sor(_proba, _fejresz, Sor(("Azon", 42), ("Nev", "  Alma "), ("Datum", DBNull.Value)));

        Assert.Equal("iparker|szallas|735638|2026-12-01|2026-12-22|42|Alma||0|", sor);
    }

    [Fact]
    public void BR07a_pipe_es_sortores_nem_csusztatja_el_az_oszlopokat()
    {
        var allomany = SorFormazo.Allomany(
            _proba,
            _fejresz,
            [Sor(("Azon", 1), ("Nev", "a|b\r\nc"), ("Datum", new DateTime(2026, 12, 2)), ("UtolsoModDatuma", new DateTime(2026, 12, 2)))]);

        var sorok = allomany.Tartalom.Split('\n');
        Assert.Equal(2, sorok.Length);
        Assert.Equal(10, sorok[1].Split('|').Length);
        Assert.Equal("iparker|szallas|735638|2026-12-01|2026-12-22|1|a;b  c|2026-12-02|0|", sorok[1]);
    }

    [Fact]
    public void BR07_allomany_fejlec_es_sorok_LF_sorveggel_zaro_sorveg_nelkul()
    {
        var allomany = SorFormazo.Allomany(
            _proba,
            _fejresz,
            [
                Sor(("Azon", 1), ("Nev", "A"), ("Datum", DBNull.Value), ("UtolsoModDatuma", new DateTime(2026, 12, 2))),
                Sor(("Azon", 2), ("Nev", "B"), ("Datum", DBNull.Value), ("UtolsoModDatuma", new DateTime(2026, 12, 3))),
            ]);

        Assert.Equal(
            SorFormazo.Fejlec(_proba) + "\n"
            + "iparker|szallas|735638|2026-12-01|2026-12-22|1|A||0|\n"
            + "iparker|szallas|735638|2026-12-01|2026-12-22|2|B||0|",
            allomany.Tartalom);
        Assert.Equal(2, allomany.SorDb);
        Assert.DoesNotContain('\r', allomany.Tartalom);
        Assert.DoesNotContain("\n\n", allomany.Tartalom, StringComparison.Ordinal);
    }

    [Fact]
    public void BR07_ures_allomany_csak_a_fejlec_sor_db_nulla()
    {
        var allomany = SorFormazo.Allomany(_proba, _fejresz, []);

        Assert.Equal(SorFormazo.Fejlec(_proba), allomany.Tartalom);
        Assert.Equal(0, allomany.SorDb);
    }

    [Fact]
    public void BR08a_az_allomany_sorai_rendezve()
    {
        var allomany = SorFormazo.Allomany(
            _proba,
            _fejresz,
            [
                Sor(("Azon", 2), ("Nev", "B"), ("Datum", DBNull.Value), ("UtolsoModDatuma", new DateTime(2026, 12, 3))),
                Sor(("Azon", 1), ("Nev", "A"), ("Datum", DBNull.Value), ("UtolsoModDatuma", new DateTime(2026, 12, 3))),
                Sor(("Azon", 3), ("Nev", "C"), ("Datum", DBNull.Value), ("UtolsoModDatuma", new DateTime(2026, 12, 2))),
            ]);

        var azonok = allomany.Tartalom.Split('\n').Skip(1).Select(s => s.Split('|')[5]);
        Assert.Equal(["3", "1", "2"], azonok);
    }

    [Theory]
    [MemberData(nameof(MindenAllomany))]
    public void BR07_minden_leiro_sora_annyi_mezobol_all_mint_a_fejlec(string adatkor, string allomany)
    {
        var leiro = AdatkorLeirok.Osszes.Single(a => a.Kod == adatkor).Allomany(allomany);
        var fejresz = new FejreszErtekek(adatkor, new DateOnly(2026, 12, 22), new DateOnly(2026, 12, 22));

        var eredmeny = SorFormazo.Allomany(
            leiro,
            fejresz,
            [MintaSor(leiro, new DateTime(2026, 12, 22, 10, 0, 0)), MintaSor(leiro, new DateTime(2026, 12, 22, 9, 0, 0))]);

        var sorok = eredmeny.Tartalom.Split('\n');
        Assert.Equal(3, sorok.Length);
        Assert.All(sorok, s => Assert.Equal(leiro.Oszlopok.Count, s.Split('|').Length));
    }

    [Fact]
    public void Hianyzo_oszlop_a_sorban_kivetelt_dob()
    {
        var ex = Assert.Throws<MezoFormazasException>(
            () => SorFormazo.Sor(_proba, _fejresz, Sor(("Azon", 1), ("Nev", "A"))));

        Assert.Contains("Datum", ex.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Nem_illo_tipus_a_sorban_kivetelt_dob()
    {
        Assert.Throws<MezoFormazasException>(
            () => SorFormazo.Sor(_proba, _fejresz, Sor(("Azon", 1), ("Nev", "A"), ("Datum", "2026-12-01"))));
    }

    [Fact]
    public void Null_argumentum_kivetelt_dob()
    {
        var sor = Sor();
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Fejlec(null!));
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Sor(null!, _fejresz, sor));
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Sor(_proba, null!, sor));
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Sor(_proba, _fejresz, null!));
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Allomany(null!, _fejresz, []));
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Allomany(_proba, null!, []));
        Assert.Throws<ArgumentNullException>(() => SorFormazo.Allomany(_proba, _fejresz, null!));
    }

    /// <summary>A leíró minden DB-oszlopára típushelyes szintetikus érték.</summary>
    private static Dictionary<string, object?> MintaSor(AllomanyLeiro leiro, DateTime modositva)
    {
        var sor = new Dictionary<string, object?>(StringComparer.Ordinal) { [leiro.Forras.DeltaOszlop] = modositva };
        foreach (var oszlop in leiro.Oszlopok)
        {
            var dbOszlop = oszlop.Forras switch
            {
                DbOszlopForras db => db.Oszlop,
                DbOszlopEleje eleje => eleje.Oszlop,
                _ => null,
            };

            if (dbOszlop is null)
            {
                continue;
            }

            sor[dbOszlop] = oszlop.Forras is DbOszlopEleje
                ? "12345678-1-42"
                : oszlop.Tipus switch
                {
                    DwhTipus.Azonosito or DwhTipus.Numerikus => 1,
                    DwhTipus.Datum => new DateTime(2026, 12, 1),
                    DwhTipus.Ev => 2026,
                    DwhTipus.Logikai => true,
                    DwhTipus.Ido => "08:00",
                    _ => "x|y",
                };
        }

        return sor;
    }
}

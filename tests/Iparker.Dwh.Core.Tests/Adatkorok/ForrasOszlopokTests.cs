using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Tests.Adatkorok;

/// <summary>A leválogatandó DB-oszlopok a leíróból (BR-01, BR-10c).</summary>
public sealed class ForrasOszlopokTests
{
    [Fact]
    public void BR10c_a_delta_oszlop_majd_a_db_forrasok_sorrendben_ismetles_nelkul()
    {
        var leiro = new AllomanyLeiro(
            "proba",
            new ForrasLeiro("Proba"),
            [
                OszlopLeiro.Db("azon", DwhTipus.Azonosito, "Azon", pk: true),
                OszlopLeiro.Eleje("ado", DwhTipus.Azonosito, "Adoszam", 8),
                OszlopLeiro.Eleje("ado_eleje", DwhTipus.Azonosito, "Adoszam", 2),
                OszlopLeiro.Ures("ures", DwhTipus.Karakteres),
                OszlopLeiro.Allando("allando", DwhTipus.Karakteres, "x"),
                OszlopLeiro.Db("nev", DwhTipus.Karakteres, "Nev"),
            ]);

        Assert.Equal([ForrasLeiro.UtolsoModDatuma, "Azon", "Adoszam", "Nev"], leiro.ForrasOszlopok);
    }

    [Fact]
    public void BR10c_minden_valos_leiro_forrasoszlopai_lefedik_a_rendezesi_oszlopokat()
    {
        foreach (var allomany in AdatkorLeirok.Osszes.SelectMany(a => a.Allomanyok))
        {
            Assert.All(allomany.RendezesiOszlopok, o => Assert.Contains(o, allomany.ForrasOszlopok));
        }
    }
}

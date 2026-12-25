using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Infrastructure.Levalogatas;

namespace Iparker.Dwh.Infrastructure.Tests.Levalogatas;

/// <summary>A leválogató SQL a leíróból (BR-01, BR-10a, BR-10b).</summary>
public sealed class LevalogatoSqlTests
{
    private static readonly OszlopLeiro[] _oszlopok =
    [
        OszlopLeiro.Db("azon", DwhTipus.Azonosito, "Azon", pk: true),
        OszlopLeiro.Db("nev", DwhTipus.Karakteres, "Nev"),
    ];

    [Fact]
    public void BR10a_felig_nyitott_intervallum_BETWEEN_nelkul()
    {
        var sql = LevalogatoSql.Epit(new AllomanyLeiro("proba", new ForrasLeiro("Proba"), _oszlopok));

        Assert.Equal(
            "SELECT t.[UtolsoModDatuma] AS [UtolsoModDatuma], t.[Azon] AS [Azon], t.[Nev] AS [Nev]"
            + " FROM [Proba] AS t"
            + " WHERE t.[UtolsoModDatuma] >= @tol AND t.[UtolsoModDatuma] < @igPlus1",
            sql);
        Assert.DoesNotContain("BETWEEN", sql, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("ORDER BY", sql, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void Pozitiv_feltetel_nagyobb_mint_nulla()
    {
        var sql = LevalogatoSql.Epit(
            new AllomanyLeiro("proba", new ForrasLeiro("Proba", [new PozitivFeltetel("TipusId")]), _oszlopok));

        Assert.EndsWith(" AND t.[TipusId] > 0", sql, StringComparison.Ordinal);
    }

    [Fact]
    public void BR10b_kapcsolt_fotabla_EXISTS_szel()
    {
        var sql = LevalogatoSql.Epit(
            new AllomanyLeiro("proba", new ForrasLeiro("Uzem", [new LetezikKapcsoltFeltetel("Szhely", "UzemAzon", "Azon")]), _oszlopok));

        Assert.EndsWith(
            " AND EXISTS (SELECT 1 FROM [Szhely] AS k WHERE k.[UzemAzon] = t.[Azon])",
            sql,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("")]
    [InlineData("1Tabla")]
    [InlineData("Tabla]; DROP TABLE x; --")]
    [InlineData("dbo.Tabla")]
    [InlineData("Tábla")]
    [InlineData("Tabla Nev")]
    public void Ervenytelen_azonosito_elutasitva(string nev)
    {
        Assert.Throws<ArgumentException>(() => LevalogatoSql.Azonosito(nev));
    }

    [Fact]
    public void Ervenytelen_tablanev_a_leiroban_elutasitva()
    {
        var leiro = new AllomanyLeiro("proba", new ForrasLeiro("Proba]--"), _oszlopok);

        Assert.Throws<ArgumentException>(() => LevalogatoSql.Epit(leiro));
    }

    [Fact]
    public void BR01_minden_valos_leirobol_epul_SQL()
    {
        foreach (var allomany in AdatkorLeirok.Osszes.SelectMany(a => a.Allomanyok))
        {
            var sql = LevalogatoSql.Epit(allomany);

            Assert.StartsWith("SELECT ", sql, StringComparison.Ordinal);
            Assert.Contains($"FROM [{allomany.Forras.Tabla}] AS t", sql, StringComparison.Ordinal);
        }
    }
}

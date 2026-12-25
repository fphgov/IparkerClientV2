using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Infrastructure.Levalogatas;

namespace Iparker.Dwh.Infrastructure.Tests.Adatbazis;

/// <summary>
/// Szintetikus séma-subset a leírókból (SPEC 15.4): a leírók forrástáblái csak a hivatkozott oszlopokkal. A delta-oszlop
/// típusa az EF-modell szerint <c>date</c>, az R-01 hat táblájában <c>datetime</c>; a számként szűrt oszlop <c>int</c>, a
/// többi <c>nvarchar</c>. A leválogatás a szűrésen és az oszlopneveken múlik, a pontos mezőtípusokon nem.
/// </summary>
internal static class TesztSema
{
    /// <summary>A táblák, amelyekben az <c>UtolsoModDatuma</c> <c>datetime</c> (R-01).</summary>
    public static readonly IReadOnlySet<string> DatetimeDeltaTablak = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "Tulajdonos", "Szakhathoz", "Kulonengedely", "Szutrend", "Bevasarlokp", "UzletKertevForm",
    };

    public static IReadOnlyList<string> CreateTableUtasitasok()
    {
        // tábla → (oszlop → típus); a DB kollációja nem különbözteti meg a kis- és nagybetűt.
        var tablak = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);

        Dictionary<string, string> Tabla(string nev)
        {
            if (!tablak.TryGetValue(nev, out var oszlopok))
            {
                oszlopok = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                tablak[nev] = oszlopok;
            }

            return oszlopok;
        }

        foreach (var allomany in AdatkorLeirok.Osszes.SelectMany(a => a.Allomanyok))
        {
            var forras = allomany.Forras;
            var oszlopok = Tabla(forras.Tabla);

            foreach (var oszlop in allomany.ForrasOszlopok)
            {
                oszlopok.TryAdd(oszlop, "nvarchar(200)");
            }

            oszlopok[forras.DeltaOszlop] = DatetimeDeltaTablak.Contains(forras.Tabla) ? "datetime" : "date";

            foreach (var feltetel in forras.Feltetelek)
            {
                switch (feltetel)
                {
                    case PozitivFeltetel p:
                        oszlopok[p.Oszlop] = "int";
                        break;
                    case LetezikKapcsoltFeltetel l:
                        Tabla(l.KapcsoltTabla).TryAdd(l.KapcsoltOszlop, "nvarchar(200)");
                        break;
                }
            }
        }

        return
        [
            .. tablak.Select(t =>
                $"CREATE TABLE {LevalogatoSql.Azonosito(t.Key)} ("
                + string.Join(", ", t.Value.Select(o => $"{LevalogatoSql.Azonosito(o.Key)} {o.Value} NULL"))
                + ")"),
        ];
    }
}

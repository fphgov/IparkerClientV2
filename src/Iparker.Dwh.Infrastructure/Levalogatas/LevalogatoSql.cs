using System.Globalization;
using System.Text;
using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Infrastructure.Levalogatas;

/// <summary>
/// A leválogató <c>SELECT</c> az állomány leírójából (BR-01, D-10). A tábla- és oszlopnevek csak a leíróból jönnek,
/// ellenőrizve és <c>[...]</c> közé téve; az értékek (<c>@tol</c>, <c>@igPlus1</c>) paraméterek. A táblanév séma-előtag
/// nélküli, mint a régi kliensben. <c>ORDER BY</c> nincs: a sorrendet a Core határozza meg (BR-08a, T-1.5).
/// </summary>
internal static class LevalogatoSql
{
    public const string TolParameter = "tol";
    public const string IgPlus1Parameter = "igPlus1";

    private const string Sajat = "t";
    private const string Kapcsolt = "k";

    /// <summary>
    /// A leválogató SQL: delta-szűrés félig nyitott intervallummal (BR-10a), a teljes rekord forrásoszlopai (BR-10c) és a
    /// leíró sorszűrő feltételei; a kapcsolt főtábla <c>EXISTS</c>-szel (BR-10b, a <c>JOIN + DISTINCT</c> megfelelője).
    /// </summary>
    /// <exception cref="ArgumentException">A leíróban SQL-azonosítónak nem alkalmas név van.</exception>
    public static string Epit(AllomanyLeiro allomany)
    {
        ArgumentNullException.ThrowIfNull(allomany);

        var forras = allomany.Forras;
        var sql = new StringBuilder();

        sql.Append("SELECT ")
            .AppendJoin(", ", allomany.ForrasOszlopok.Select(o => $"{Sajat}.{Azonosito(o)} AS {Azonosito(o)}"))
            .Append(CultureInfo.InvariantCulture, $" FROM {Azonosito(forras.Tabla)} AS {Sajat}")
            .Append(CultureInfo.InvariantCulture, $" WHERE {Sajat}.{Azonosito(forras.DeltaOszlop)} >= @{TolParameter}")
            .Append(CultureInfo.InvariantCulture, $" AND {Sajat}.{Azonosito(forras.DeltaOszlop)} < @{IgPlus1Parameter}");

        foreach (var feltetel in forras.Feltetelek)
        {
            sql.Append(" AND ").Append(Feltetel(feltetel));
        }

        return sql.ToString();
    }

    /// <summary>Egy leíróbeli név <c>[...]</c> közé téve; csak ASCII betű, számjegy és <c>_</c> lehet, számjeggyel nem kezdődhet.</summary>
    /// <exception cref="ArgumentException">A név nem alkalmas SQL-azonosítónak.</exception>
    internal static string Azonosito(string nev)
    {
        var ervenyes = nev.Length > 0
            && !char.IsAsciiDigit(nev[0])
            && nev.All(c => char.IsAsciiLetterOrDigit(c) || c == '_');

        return ervenyes
            ? "[" + nev + "]"
            : throw new ArgumentException($"A leíróban érvénytelen SQL-azonosító van: '{nev}'.", nameof(nev));
    }

    private static string Feltetel(SorFeltetel feltetel) => feltetel switch
    {
        PozitivFeltetel p => $"{Sajat}.{Azonosito(p.Oszlop)} > 0",
        LetezikKapcsoltFeltetel l =>
            $"EXISTS (SELECT 1 FROM {Azonosito(l.KapcsoltTabla)} AS {Kapcsolt}"
            + $" WHERE {Kapcsolt}.{Azonosito(l.KapcsoltOszlop)} = {Sajat}.{Azonosito(l.SajatOszlop)})",
        _ => throw new ArgumentException($"Ismeretlen sorfeltétel: {feltetel.GetType().Name}.", nameof(feltetel)),
    };
}

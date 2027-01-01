using System.Globalization;
using System.Text.RegularExpressions;
using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// A DWH 203-as hibaüzenetének értelmezése (BR-58/3): a DWH szerinti utolsó sikeres intervallum kiolvasása, pl.
/// <c>Hibas ido intervallum az utolso sikeres intervallum (20261210 - 20261211)</c>.
/// </summary>
/// <remarks>
/// A minta a teljes szövegen keres, a hibanapló oszlopszerkezetétől függetlenül (NY-03; pontosítás 0.25). A hibanapló
/// többi része (BR-63, 210) a T-1.11-ben.
/// </remarks>
public static partial class Hibauzenet203
{
    private const string NapFormatum = "yyyyMMdd";

    /// <summary>
    /// A DWH szerinti utolsó sikeres intervallum a szövegből.
    /// </summary>
    /// <param name="szoveg">A hibanapló vagy a DWH-státusz szövege.</param>
    /// <returns>
    /// Az intervallum <see cref="IntervallumForrasa.Hibauzenet203"/> forrással, az üzenet a megtalált szövegrész; vagy
    /// <see langword="null"/>, ha nincs benne intervallum, ha egy dátum érvénytelen, ha az eleje későbbi a végénél, vagy
    /// ha több, egymástól eltérő intervallum szerepel benne (ilyenkor nem egyértelmű, melyik igaz).
    /// </returns>
    public static DwhIntervallum? Intervallum(string? szoveg)
    {
        if (string.IsNullOrEmpty(szoveg))
        {
            return null;
        }

        var talalatok = Minta().Matches(szoveg);
        if (talalatok.Count == 0)
        {
            return null;
        }

        KuldesiIdoszak? idoszak = null;
        foreach (Match talalat in talalatok)
        {
            if (!Nap(talalat.Groups["a"].Value, out var tol) || !Nap(talalat.Groups["b"].Value, out var ig) || tol > ig)
            {
                return null;
            }

            var ez = new KuldesiIdoszak(tol, ig);
            if (idoszak is not null && idoszak != ez)
            {
                return null;
            }

            idoszak = ez;
        }

        return new DwhIntervallum(idoszak!.Value, IntervallumForrasa.Hibauzenet203, talalatok[0].Value);
    }

    private static bool Nap(string ertek, out DateOnly nap) =>
        DateOnly.TryParseExact(ertek, NapFormatum, CultureInfo.InvariantCulture, DateTimeStyles.None, out nap);

    [GeneratedRegex(
        @"Hib[aá]s\s+id[oő]\s*intervallum\s+az\s+utols[oó]\s+sikeres\s+intervallum\s*\(\s*(?<a>\d{8})\s*-\s*(?<b>\d{8})\s*\)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        1000)]
    private static partial Regex Minta();
}

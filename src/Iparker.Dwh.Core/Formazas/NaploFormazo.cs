using System.Globalization;
using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// A csomagbeli napló (<c>.log</c>) tartalma (BR-09): a csomag minden <c>.dat</c> állományához
/// pontosan egy <c>&lt;fajlnev&gt;|&lt;idoszak_tol&gt;|&lt;idoszak_ig&gt;|&lt;sor_db&gt;</c> sor, fejléc
/// nélkül, <c>\n</c>-nel elválasztva és záró sorvég nélkül, mint a régi kliens <c>Trim('\n')</c>
/// utáni kimenete. A sorrend az adatkör állománysorrendje, amely a régi kliens naplósorrendje.
/// </summary>
public static class NaploFormazo
{
    /// <summary>A napló szövege.</summary>
    /// <param name="adatkor">Az adatkör; az állományai adják a sorok sorrendjét.</param>
    /// <param name="fejresz">A csomag adatköre és időszaka.</param>
    /// <param name="allomanyok">A formázott állományok az állománynév szerint; minden állomány szerepel benne.</param>
    /// <exception cref="ArgumentException">
    /// Az adatkör nem egyezik, vagy az <paramref name="allomanyok"/>-ból hiányzik egy állomány, illetve
    /// az adatkörben nem szereplő állomány van benne.
    /// </exception>
    public static string Naplo(
        AdatkorLeiro adatkor,
        FejreszErtekek fejresz,
        IReadOnlyDictionary<string, FormazottAllomany> allomanyok)
    {
        ArgumentNullException.ThrowIfNull(adatkor);
        ArgumentNullException.ThrowIfNull(fejresz);
        ArgumentNullException.ThrowIfNull(allomanyok);

        if (fejresz.AdatkorKod != adatkor.Kod)
        {
            throw new ArgumentException(
                $"A fejrész adatköre ('{fejresz.AdatkorKod}') nem egyezik az adatkörrel ('{adatkor.Kod}').",
                nameof(fejresz));
        }

        var ismeretlen = allomanyok.Keys.FirstOrDefault(nev => !adatkor.Allomanyok.Any(a => a.Nev == nev));
        if (ismeretlen is not null)
        {
            throw new ArgumentException($"{adatkor.Kod}: ismeretlen állomány: '{ismeretlen}'.", nameof(allomanyok));
        }

        var tol = fejresz.Ertek(FejreszMezo.IdoszakTol);
        var ig = fejresz.Ertek(FejreszMezo.IdoszakIg);

        return string.Join(
            SorFormazo.SorVeg,
            adatkor.Allomanyok.Select(leiro =>
            {
                if (!allomanyok.TryGetValue(leiro.Nev, out var allomany))
                {
                    throw new ArgumentException($"{adatkor.Kod}: hiányzik az állomány: '{leiro.Nev}' (BR-09).", nameof(allomanyok));
                }

                // BR-23: az üres állomány sora 0 sorszámot mutat.
                return string.Join(
                    SorFormazo.MezoElvalaszto,
                    AllomanyNev.Alapnev(fejresz, leiro.Nev),
                    tol,
                    ig,
                    allomany.SorDb.ToString(CultureInfo.InvariantCulture));
            }));
    }
}

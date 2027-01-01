using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Csomag;

/// <summary>
/// A tar.gz-be kerülő állománylista ellenőrzése (BR-09a, BR-06a): legalább egy <c>.dat</c> és pontosan egy
/// <c>.log</c>, könyvtár nélküli, egyedi, csak kisbetűből, számjegyből és <c>_</c>-ből álló nevek.
/// </summary>
public static class CsomagAllomanyEllenorzes
{
    /// <summary>Az adatállomány kiterjesztése.</summary>
    public const string DatKiterjesztes = ".dat";

    /// <summary>A napló kiterjesztése.</summary>
    public const string LogKiterjesztes = ".log";

    /// <summary>Ellenőrzi a listát, és visszaadja az archívum sorrendjében (ordinális névrend, mint a régi kliensben).</summary>
    /// <param name="allomanyok">Az állományok.</param>
    /// <exception cref="ArgumentException">A lista nem felel meg.</exception>
    public static IReadOnlyList<CsomagAllomany> Ellenoriz(IReadOnlyList<CsomagAllomany> allomanyok)
    {
        ArgumentNullException.ThrowIfNull(allomanyok);

        var datDb = 0;
        var logDb = 0;
        var nevek = new HashSet<string>(StringComparer.Ordinal);

        foreach (var allomany in allomanyok)
        {
            ArgumentNullException.ThrowIfNull(allomany, nameof(allomanyok));
            var nev = allomany.Nev ?? throw new ArgumentException("Hiányzó állománynév.", nameof(allomanyok));

            if (nev.EndsWith(DatKiterjesztes, StringComparison.Ordinal))
            {
                datDb++;
            }
            else if (nev.EndsWith(LogKiterjesztes, StringComparison.Ordinal))
            {
                logDb++;
            }
            else
            {
                throw new ArgumentException($"Csak .dat és .log állomány lehet a csomagban: '{nev}' (BR-09a).", nameof(allomanyok));
            }

            // A kiterjesztés előtti rész: csak kisbetű, számjegy és _, így könyvtárelválasztó sem lehet benne.
            if (!AllomanyLeiro.ErvenyesNev(nev[..^DatKiterjesztes.Length]))
            {
                throw new ArgumentException(
                    $"Érvénytelen állománynév: '{nev}' (csak kisbetű, számjegy és _, könyvtár nélkül; BR-06a, BR-09a).",
                    nameof(allomanyok));
            }

            if (!nevek.Add(nev))
            {
                throw new ArgumentException($"Kétszer szereplő állománynév: '{nev}'.", nameof(allomanyok));
            }
        }

        if (datDb == 0)
        {
            throw new ArgumentException("A csomagban legalább egy .dat állománynak kell lennie (BR-09a).", nameof(allomanyok));
        }

        if (logDb != 1)
        {
            throw new ArgumentException($"A csomagban pontosan egy .log állomány lehet, most {logDb} van (BR-09a).", nameof(allomanyok));
        }

        return [.. allomanyok.OrderBy(a => a.Nev, StringComparer.Ordinal)];
    }
}

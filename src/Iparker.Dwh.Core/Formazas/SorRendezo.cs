using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// A delta-állomány sorainak rendezése (BR-08a): a változás időpontja szerint növekvően, azonos
/// időpontnál az elsődleges kulcs forrásoszlopai szerint. Memóriában rendez, hogy a sorrend ne függjön
/// a DB kollációjától (döntés 2026-12-23, T-1.5). A rendezés stabil; a NULL a legkisebb; a szöveg
/// ordinálisan hasonlít.
/// </summary>
public static class SorRendezo
{
    /// <summary>A sorok rendezve, a <see cref="AllomanyLeiro.RendezesiOszlopok"/> szerint.</summary>
    /// <param name="leiro">Az állomány leírója.</param>
    /// <param name="sorok">A nyers sorok; kulcsuk a DB-oszlopnév.</param>
    /// <exception cref="MezoFormazasException">
    /// Hiányzó rendezési oszlop, egy oszlopban eltérő típusú értékek, vagy nem rendezhető típus.
    /// </exception>
    public static IReadOnlyList<IReadOnlyDictionary<string, object?>> Rendez(
        AllomanyLeiro leiro,
        IEnumerable<IReadOnlyDictionary<string, object?>> sorok)
    {
        ArgumentNullException.ThrowIfNull(leiro);
        ArgumentNullException.ThrowIfNull(sorok);

        var oszlopok = leiro.RendezesiOszlopok;
        var kulcsos = sorok
            .Select(sor => (Sor: sor, Kulcs: oszlopok.Select(o => NullHelyett(NyersSor.Ertek(leiro, sor, o))).ToArray()))
            .ToList();

        // A típusokat rendezés előtt ellenőrizzük: a comparerből dobott kivételt a rendezés becsomagolná.
        for (var i = 0; i < oszlopok.Count; i++)
        {
            EllenorizTipus(leiro, oszlopok[i], kulcsos.Select(x => x.Kulcs[i]));
        }

        return [.. kulcsos.OrderBy(x => x.Kulcs, KulcsComparer.Peldany).Select(x => x.Sor)];
    }

    private static object? NullHelyett(object? ertek) => ertek is DBNull ? null : ertek;

    private static void EllenorizTipus(AllomanyLeiro leiro, string oszlop, IEnumerable<object?> ertekek)
    {
        Type? tipus = null;
        foreach (var ertek in ertekek)
        {
            if (ertek is null)
            {
                continue;
            }

            if (ertek is not IComparable)
            {
                throw new MezoFormazasException($"{leiro.Nev}.{oszlop}: a(z) {ertek.GetType().Name} típus nem rendezhető (BR-08a).");
            }

            tipus ??= ertek.GetType();
            if (ertek.GetType() != tipus)
            {
                throw new MezoFormazasException(
                    $"{leiro.Nev}.{oszlop}: a rendezési oszlopban eltérő típusú értékek vannak ({tipus.Name}, {ertek.GetType().Name}).");
            }
        }
    }

    /// <summary>Lexikografikus összehasonlítás; a típusok már ellenőrzöttek (azonosak és <see cref="IComparable"/>).</summary>
    private sealed class KulcsComparer : IComparer<object?[]>
    {
        public static readonly KulcsComparer Peldany = new();

        public int Compare(object?[]? x, object?[]? y)
        {
            ArgumentNullException.ThrowIfNull(x);
            ArgumentNullException.ThrowIfNull(y);

            for (var i = 0; i < x.Length; i++)
            {
                var eredmeny = Ertekek(x[i], y[i]);
                if (eredmeny != 0)
                {
                    return eredmeny;
                }
            }

            return 0;
        }

        private static int Ertekek(object? x, object? y) => (x, y) switch
        {
            (null, null) => 0,
            (null, _) => -1,
            (_, null) => 1,
            (string s, string t) => string.CompareOrdinal(s, t),
            _ => ((IComparable)x).CompareTo(y),
        };
    }
}

namespace Iparker.Dwh.Core.Szivveres;

/// <summary>
/// A szívverés üteme és az egészség szabálya (SPEC 9.4/4, 9.4/7, NFR-31, 0.23): a worker percenként ír, és egészséges,
/// amíg az utolsó sikeres írás legfeljebb három ütemnyi (3 perc) régi. Az első sikeres írás előtt nem egészséges; a
/// konténer indulási türelmi ideje (<c>start_period</c>) ezt fedi.
/// </summary>
public static class SzivveresSzabaly
{
    /// <summary>A szívverés üteme.</summary>
    public static readonly TimeSpan Utem = TimeSpan.FromMinutes(1);

    /// <summary>Ennél régebbi utolsó sikeres szívverésnél a worker nem egészséges.</summary>
    public static readonly TimeSpan Kuszob = TimeSpan.FromMinutes(3);

    /// <summary>Igaz, ha a worker egészséges.</summary>
    /// <param name="utolsoSikeres">Az utolsó sikeres szívverés; <c>null</c>, ha még nem volt.</param>
    /// <param name="most">A jelen időpont.</param>
    public static bool Egeszseges(DateTimeOffset? utolsoSikeres, DateTimeOffset most) =>
        utolsoSikeres is { } u && most - u <= Kuszob;
}

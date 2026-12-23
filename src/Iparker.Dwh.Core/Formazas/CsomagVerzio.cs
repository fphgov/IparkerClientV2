namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// A csomagverzió (<c>KuldesSorszama</c>) képzése (BR-14). A csomagnévnek egyedinek kell lennie, mert a DWH
/// ugyanazt a nevet „A csomag már létezik.” hibával elutasítja (R-15).
/// </summary>
public static class CsomagVerzio
{
    /// <summary>
    /// A következő küldés sorszáma: a korábbi sorszámok legnagyobbika + 1, korábbi küldés nélkül 0.
    /// </summary>
    /// <param name="korabbiSorszamok">
    /// Az azonos adatkörű és azonos <c>tol</c>–<c>ig</c> időszakú korábbi küldések <c>KuldesSorszama</c> értékei,
    /// <b>állapottól függetlenül</b> (BR-14, SPEC 0.7): a hézag nem hiba, a kihagyott feltöltött küldés viszont
    /// névütközést okoz.
    /// </param>
    public static int Kovetkezo(IEnumerable<int> korabbiSorszamok)
    {
        ArgumentNullException.ThrowIfNull(korabbiSorszamok);

        var legnagyobb = -1;
        foreach (var sorszam in korabbiSorszamok)
        {
            ArgumentOutOfRangeException.ThrowIfNegative(sorszam, nameof(korabbiSorszamok));
            legnagyobb = Math.Max(legnagyobb, sorszam);
        }

        return checked(legnagyobb + 1);
    }
}

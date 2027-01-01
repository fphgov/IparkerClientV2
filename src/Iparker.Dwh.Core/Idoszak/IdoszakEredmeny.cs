namespace Iparker.Dwh.Core.Idoszak;

/// <summary>
/// Az időszak-szabály (BR-10) eredménye egy adatkörre.
/// </summary>
public abstract record IdoszakEredmeny
{
    private IdoszakEredmeny()
    {
    }

    /// <summary>
    /// Van küldendő időszak: az utolsó sikeres küldés vége + 1 naptól tegnapig (BR-10, BR-11, BR-12).
    /// </summary>
    /// <param name="Idoszak">A küldendő időszak.</param>
    public sealed record Kuldendo(KuldesiIdoszak Idoszak) : IdoszakEredmeny;

    /// <summary>
    /// A lánc naprakész (<c>tol &gt; ig</c>), nincs teendő (BR-10, R-18).
    /// </summary>
    /// <param name="KovetkezoTol">Az a nap, amelytől a következő küldés indul, ha eljön az ideje.</param>
    public sealed record Naprakesz(DateOnly KovetkezoTol) : IdoszakEredmeny;

    /// <summary>
    /// Az adatkörben még nincs sikeres küldés: a feladat hibával leáll, kézi beavatkozás kell (BR-13).
    /// </summary>
    public sealed record NincsKiindulopont : IdoszakEredmeny;
}

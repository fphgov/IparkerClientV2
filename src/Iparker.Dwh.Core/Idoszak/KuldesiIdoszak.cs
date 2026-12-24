namespace Iparker.Dwh.Core.Idoszak;

/// <summary>
/// Egy küldés időszaka: a <c>tol</c> és az <c>ig</c> nap, mindkettő benne van (BR-10). Fordított időszak nem hozható
/// létre, mert a DWH azt „Időszaktól nem lehet később, mint időszak ig” hibával elutasítja (R-18).
/// </summary>
public readonly record struct KuldesiIdoszak
{
    /// <summary>
    /// Létrehoz egy időszakot.
    /// </summary>
    /// <param name="tol">Az időszak első napja.</param>
    /// <param name="ig">Az időszak utolsó napja.</param>
    /// <exception cref="ArgumentException">Ha <paramref name="tol"/> későbbi, mint <paramref name="ig"/> (R-18).</exception>
    public KuldesiIdoszak(DateOnly tol, DateOnly ig)
    {
        if (tol > ig)
        {
            throw new ArgumentException($"Az időszak eleje ({tol:yyyy-MM-dd}) nem lehet későbbi, mint a vége ({ig:yyyy-MM-dd}).", nameof(tol));
        }

        Tol = tol;
        Ig = ig;
    }

    /// <summary>Az időszak első napja (<c>IdoszakEleje</c>).</summary>
    public DateOnly Tol { get; }

    /// <summary>Az időszak utolsó napja (<c>IdoszakVege</c>).</summary>
    public DateOnly Ig { get; }
}

namespace Iparker.Dwh.Core.Idoszak;

/// <summary>
/// Az időszak-szabály (BR-10 – BR-13, BR-15, R-18). A képlet a régi kliensé (<c>BasePackage.cs</c>): <c>tol</c> = az
/// utolsó sikeres küldés <c>IdoszakVege</c> + 1, <c>ig</c> = tegnap. Eltérések: a <c>tol &gt; ig</c> eset nem
/// küldés (R-18), a hibás előző küldést nem kezeli állapotonként másként (R-02), és a nap explicit időzónából jön.
/// </summary>
public static class IdoszakSzabaly
{
    /// <summary>
    /// Kiszámolja az adatkör következő küldési időszakát.
    /// </summary>
    /// <param name="utolsoSikeresIdoszakVege">
    /// Az adatkör utolsó sikeres (50 vagy 6) küldésének <c>IdoszakVege</c> értéke, ha van ilyen. A hibás küldések
    /// nem számítanak, így a hibás időszak a következő küldésben újra benne lesz (BR-12).
    /// </param>
    /// <param name="tegnap">Az üzleti időzóna szerinti tegnapi nap (<see cref="UzletiNap.Tegnap"/>).</param>
    public static IdoszakEredmeny Szamol(DateOnly? utolsoSikeresIdoszakVege, DateOnly tegnap)
    {
        if (utolsoSikeresIdoszakVege is not { } vege)
        {
            return new IdoszakEredmeny.NincsKiindulopont();
        }

        var tol = vege.AddDays(1);
        return tol > tegnap
            ? new IdoszakEredmeny.Naprakesz(tol)
            : new IdoszakEredmeny.Kuldendo(new KuldesiIdoszak(tol, tegnap));
    }

    /// <summary>
    /// Az időszak vége legfeljebb a tegnapi nap lehet, mert a DWH a későbbi <c>idoszakIg</c>-et elutasítja (BR-15).
    /// </summary>
    /// <param name="ig">A vizsgált időszak vége (pl. admin által megadott dry-run időszak, FR-12).</param>
    /// <param name="tegnap">Az üzleti időzóna szerinti tegnapi nap.</param>
    public static bool IgMegengedett(DateOnly ig, DateOnly tegnap) => ig <= tegnap;
}

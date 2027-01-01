using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Az automatikus egyeztetés (FR-08, 6.9a) a DWH 203-as hibaüzenete alapján (BR-58/3). A státuszlekérdezés hívja, miután
/// a küldés 203-as vagy 210-es állapotot kapott, és a hibanapló megjött (pontosítás 0.25).
/// </summary>
public interface IAutomatikusEgyeztetes
{
    /// <summary>
    /// Kiolvassa a hibanaplóból a DWH szerinti utolsó sikeres intervallumot, és a BR-59 szerint egyeztet.
    /// </summary>
    /// <param name="kuldes">Az elutasított küldés.</param>
    /// <param name="ujStatusz">A küldés DWH szerinti új állapota.</param>
    /// <param name="hibanaplo">A hibanapló szövege.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>
    /// Az egyeztetés eredménye; <see langword="null"/>, ha nem kellett: az állapot nem 203 és nem 210, vagy 210-nél a
    /// hibanaplóban nincs 203-as intervallum.
    /// </returns>
    Task<EgyeztetesEredmeny?> HibanaplobolAsync(
        FeladatKuldes kuldes,
        int ujStatusz,
        string hibanaplo,
        int kuldesFeladatId,
        CancellationToken cancellationToken);
}

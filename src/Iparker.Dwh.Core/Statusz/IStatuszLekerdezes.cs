using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Statusz;

/// <summary>
/// A függő (3, 0) küldések DWH-státuszának lekérdezése (FR-03, FR-04, BR-51, BR-62). A megvalósítás a
/// <see cref="StatuszLekerdezes"/>; a napi küldés (BR-51) ezen az interfészen át hívja.
/// </summary>
public interface IStatuszLekerdezes
{
    /// <summary>Egy függő küldés státuszának lekérdezése, az állapotváltással és a hibanaplóval.</summary>
    /// <param name="kuldes">A küldés; állapota 3 vagy 0.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat (a <c>KuldesLogEsemeny</c>-hez).</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task<StatuszLekerdezesEredmeny> LekerdezAsync(FeladatKuldes kuldes, int kuldesFeladatId, CancellationToken cancellationToken);

    /// <summary>
    /// Egy megadott küldés lekérdezése (kézi kérés, FR-10). A küldés függőségét a feladat-validáció (FR-19) már
    /// ellenőrizte; ha a küldés nincs meg, vagy közben nem függő, <see langword="null"/>.
    /// </summary>
    /// <param name="kuldesLogId">A küldés.</param>
    /// <param name="adatkorId">A feladat adatköre; <see langword="null"/> esetén mindkettő.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task<StatuszLekerdezesEredmeny?> EgyetAsync(int kuldesLogId, int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken);

    /// <summary>Az összes függő küldés lekérdezése, azonosító szerint növekvő sorrendben (FR-03).</summary>
    /// <param name="adatkorId">Az adatkör; <see langword="null"/> esetén mindkettő.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task<IReadOnlyList<StatuszLekerdezesEredmeny>> FuggoketAsync(int? adatkorId, int kuldesFeladatId, CancellationToken cancellationToken);
}

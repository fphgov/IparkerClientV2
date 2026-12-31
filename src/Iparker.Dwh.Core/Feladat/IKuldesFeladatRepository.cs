namespace Iparker.Dwh.Core.Feladat;

/// <summary>A <c>KuldesFeladat</c> elérése (SPEC 8.2); a feladatfeldolgozó (T-3.5) bővíti.</summary>
public interface IKuldesFeladatRepository
{
    /// <summary>
    /// A <see cref="FeladatAllapot.Fut"/> állapotú feladatok lezárása <see cref="FeladatAllapot.Hibas"/> állapottal, a
    /// befejezés idejével és az <paramref name="uzenet"/> eredményüzenettel (BR-55: a futtató worker leállt).
    /// </summary>
    /// <returns>A lezárt feladatok azonosítói.</returns>
    Task<IReadOnlyList<int>> FutokatLezarAsync(string uzenet, CancellationToken cancellationToken);

    /// <summary>
    /// Ütemezett feladat beszúrása (SPEC 9.4/1, 0.19): <paramref name="tipus"/>, <see cref="FeladatForras.Utemezett"/>,
    /// <see cref="FeladatAllapot.Varakozik"/>, adatkör nélkül (mindkét adatkör), a kérés ideje a jelen. Idempotens: ha az
    /// üzleti napon (a <c>KeresIdopontja</c> napja az üzleti időzónában) már van ilyen típusú ütemezett feladat, bármilyen
    /// állapotban, nem szúr be újat. Párhuzamos hívásból is legfeljebb egy sor lesz.
    /// </summary>
    /// <param name="tipus"><see cref="FeladatTipus.NapiKuldes"/> vagy <see cref="FeladatTipus.StatuszLekerdezes"/>.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>Az új feladat azonosítója, vagy <c>null</c>, ha a napra már volt ütemezett feladat.</returns>
    Task<int?> UtemezettetBeszurAsync(FeladatTipus tipus, CancellationToken cancellationToken);
}

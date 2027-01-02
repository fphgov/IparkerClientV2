namespace Iparker.Dwh.Core.Feladat;

/// <summary>A <c>KuldesFeladat</c> elérése (SPEC 8.2): indulás, ütemező, feladatfeldolgozó.</summary>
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

    /// <summary>
    /// A legrégebbi (<c>KeresIdopontja</c>, majd <c>Id</c> szerint) <see cref="FeladatAllapot.Varakozik"/> feladat kivétele:
    /// egyetlen atomikus utasítással <see cref="FeladatAllapot.Fut"/> állapotba teszi, beírja a kezdés idejét és a
    /// <paramref name="workerPeldany"/>-t (SPEC 9.4/2). Két párhuzamos hívás nem kaphatja ugyanazt a feladatot.
    /// </summary>
    /// <param name="workerPeldany">A <c>WorkerPeldany</c> oszlop: gépnév és verzió.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>A kivett feladat, vagy <see langword="null"/>, ha nincs várakozó.</returns>
    Task<KivettFeladat?> KovetkezotKiveszAsync(string workerPeldany, CancellationToken cancellationToken);

    /// <summary>
    /// Egy <see cref="FeladatAllapot.Fut"/> feladat lezárása a <paramref name="lezaras"/> szerint, a befejezés idejével.
    /// Más állapotú feladatot nem módosít.
    /// </summary>
    /// <returns>Igaz, ha a feladat futott, és le lett zárva.</returns>
    Task<bool> LezarAsync(int kuldesFeladatId, FeladatLezaras lezaras, CancellationToken cancellationToken);

    /// <summary>Egy feladat beolvasása azonosító szerint, állapottól függetlenül (BR-59d: az előnézet feladata).</summary>
    /// <param name="kuldesFeladatId">A feladat.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>A feladat, vagy <see langword="null"/>, ha nincs ilyen.</returns>
    Task<TaroltFeladat?> LekerAsync(int kuldesFeladatId, CancellationToken cancellationToken);
}

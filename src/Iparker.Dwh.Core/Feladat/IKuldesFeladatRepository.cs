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
}

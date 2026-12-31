namespace Iparker.Dwh.Core.Zarolas;

/// <summary>
/// A környezetenként egyetlen küldési művelet zárja (BR-70, FR-20). Adatbázis-zár, ezért két worker vagy egy másik kliens
/// ugyanazon az adatbázison is beleütközik.
/// </summary>
public interface IKuldesiZar
{
    /// <summary>
    /// Megpróbálja megszerezni a zárat. Ha a <paramref name="varakozas"/> alatt sem szabadul fel, <see langword="null"/>;
    /// a megszerzett zárat a visszaadott objektum eldobása engedi el.
    /// </summary>
    /// <param name="varakozas">Legfeljebb ennyit vár; <see cref="TimeSpan.Zero"/> esetén nem vár.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <exception cref="KuldesiZarHibaException">A zárkérés nem várakozás miatt bukott el (holtpont, megszakítás, hiba).</exception>
    Task<IKuldesiZarolas?> MegszerezAsync(TimeSpan varakozas, CancellationToken cancellationToken);
}

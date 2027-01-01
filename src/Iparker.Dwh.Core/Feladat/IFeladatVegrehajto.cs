namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Egy feladattípus végrehajtója (SPEC 9.4/2, FR-10 – FR-21). A <see cref="FeladatFeldolgozas"/> a küldési zár alatt,
/// az újravalidálás (FR-19) után hívja; a lezárást a feldolgozó végzi a visszaadott <see cref="FeladatLezaras"/>-sal.
/// Nem várt hibánál kivételt dobhat: a feldolgozó <see cref="FeladatAllapot.Hibas"/>-ra zárja a feladatot.
/// </summary>
public interface IFeladatVegrehajto
{
    /// <summary>A kezelt feladattípus; típusonként legfeljebb egy végrehajtó lehet.</summary>
    FeladatTipus Tipus { get; }

    /// <summary>Végrehajtja a feladatot.</summary>
    /// <param name="feladat">A feladat, az érvényes kéréssel és a validáció szerinti időszakkal.</param>
    /// <param name="cancellationToken">Megszakítás (a worker leállása).</param>
    Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken);
}

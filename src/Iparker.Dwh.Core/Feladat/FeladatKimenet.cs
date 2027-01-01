namespace Iparker.Dwh.Core.Feladat;

/// <summary>Egy feldolgozott feladat kimenetele.</summary>
public enum FeladatKimenet
{
    /// <summary>A végrehajtó lefutott; a lezárás az ő eredménye (<see cref="FeladatAllapot.Kesz"/> vagy <see cref="FeladatAllapot.Hibas"/>).</summary>
    Vegrehajtva,

    /// <summary>A paraméterek vagy az újravalidálás elutasította (FR-19).</summary>
    Ervenytelen,

    /// <summary>A típushoz nincs végrehajtó.</summary>
    NincsVegrehajto,

    /// <summary>A végrehajtás váratlan hibával állt le.</summary>
    Kivetel,

    /// <summary>A worker leállítása megszakította.</summary>
    Megszakitva,
}

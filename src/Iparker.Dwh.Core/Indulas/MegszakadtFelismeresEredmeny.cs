namespace Iparker.Dwh.Core.Indulas;

/// <summary>A megszakadt küldések felismerésének eredménye (BR-55).</summary>
/// <param name="ZarFoglaltVolt">A küldési zár foglalt volt: a felismerés nem futott, semmi nem változott.</param>
/// <param name="LezartFeladatok">A <c>Hibas</c> állapotba lezárt, korábban <c>Fut</c> feladatok.</param>
/// <param name="Kuldesek">A 901 állapotba váltott küldések.</param>
/// <param name="Utkozottek">A küldések, amelyek állapota a váltás előtt megváltozott, ezért nem váltak 901-re.</param>
public sealed record MegszakadtFelismeresEredmeny(
    bool ZarFoglaltVolt,
    IReadOnlyList<int> LezartFeladatok,
    IReadOnlyList<MegszakadtKuldes> Kuldesek,
    IReadOnlyList<int> Utkozottek)
{
    /// <summary>A zár foglalt volt.</summary>
    public static MegszakadtFelismeresEredmeny ZarFoglalt { get; } = new(true, [], [], []);
}

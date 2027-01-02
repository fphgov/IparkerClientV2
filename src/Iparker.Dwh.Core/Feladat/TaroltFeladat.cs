namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Egy <c>KuldesFeladat</c> sor (8.2) a más feladatra hivatkozó végrehajtáshoz: a lánc-igazítás végrehajtása így olvassa
/// az előnézet feladatát (BR-59d, <c>ElonezetFeladatId</c>). A szöveges mezők úgy, ahogy a táblában vannak.
/// </summary>
/// <param name="Id">A feladat azonosítója.</param>
/// <param name="Tipus">A <c>Tipus</c> oszlop.</param>
/// <param name="AdatkorId">Az adatkör.</param>
/// <param name="Parameterek">A <c>Parameterek</c> JSON.</param>
/// <param name="Allapot">Az <c>Allapot</c> oszlop (<see cref="FeladatAllapot"/>).</param>
/// <param name="EredmenyUzenet">Az <c>EredmenyUzenet</c> oszlop.</param>
public sealed record TaroltFeladat(
    int Id,
    string Tipus,
    int? AdatkorId,
    string? Parameterek,
    string Allapot,
    string? EredmenyUzenet);

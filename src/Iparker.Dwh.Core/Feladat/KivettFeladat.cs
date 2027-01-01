namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A feldolgozásra kivett feladat (<c>KuldesFeladat</c>, 8.2): a sor a kivétellel <see cref="FeladatAllapot.Fut"/>
/// állapotba került. A szöveges mezők úgy, ahogy a táblában vannak; a beolvasás a <see cref="FeladatParameterek"/> dolga.
/// </summary>
/// <param name="Id">A feladat azonosítója.</param>
/// <param name="Tipus">A <c>Tipus</c> oszlop (<see cref="FeladatTipus"/> tagneve).</param>
/// <param name="Forras">A <c>Forras</c> oszlop (<see cref="FeladatForras"/> tagneve).</param>
/// <param name="AdatkorId">Az adatkör; <see langword="null"/> = mindkettő vagy nincs.</param>
/// <param name="Parameterek">A <c>Parameterek</c> JSON.</param>
/// <param name="Indoklas">A kérő indoklása.</param>
/// <param name="KeresIdopontja">A kérés ideje (helyi idő, 0.14).</param>
public sealed record KivettFeladat(
    int Id,
    string Tipus,
    string Forras,
    int? AdatkorId,
    string? Parameterek,
    string? Indoklas,
    DateTime KeresIdopontja);

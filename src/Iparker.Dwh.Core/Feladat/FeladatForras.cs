namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A <c>KuldesFeladat.Forras</c> értékei (8.2). A tagnevek a DB-ben tárolt szöveggel egyeznek (8.3).
/// </summary>
public enum FeladatForras
{
    /// <summary>A worker ütemezője hozta létre.</summary>
    Utemezett,

    /// <summary>A webes admin modulból kérték.</summary>
    Kezi,
}

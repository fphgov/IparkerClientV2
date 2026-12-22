namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// A forrástábla egy szöveges oszlopának első <see cref="Hossz"/> karaktere (a régi kliens
/// <c>adoszam.Substring(0, n)</c> leképezése). Üres vagy NULL érték esetén a mező üres.
/// </summary>
public sealed record DbOszlopEleje(string Oszlop, int Hossz) : OszlopForras;

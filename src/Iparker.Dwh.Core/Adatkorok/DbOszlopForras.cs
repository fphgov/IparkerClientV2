namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// A forrástábla egy oszlopa. Ha <see cref="NullErtek"/> meg van adva, NULL esetén ez kerül a mezőbe
/// (a régi kliens <c>SafeGetInt</c> hívása NULL-ra <c>0</c>-t ír; kompatibilitás).
/// </summary>
public sealed record DbOszlopForras(string Oszlop, string? NullErtek = null) : OszlopForras;

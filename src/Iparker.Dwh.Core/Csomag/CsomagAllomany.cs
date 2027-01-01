namespace Iparker.Dwh.Core.Csomag;

/// <summary>A csomagba (tar.gz) kerülő egy állomány: a fájlnév könyvtár nélkül és a végleges bájtok (BR-09a).</summary>
/// <param name="Nev">A fájlnév kiterjesztéssel (pl. <c>iparker_szallas_735638_szhely_735638_20261230_20261230.dat</c>).</param>
/// <param name="Tartalom">A fájl bájtjai (UTF-8, BOM nélkül, BR-09b).</param>
public sealed record CsomagAllomany(string Nev, ReadOnlyMemory<byte> Tartalom);

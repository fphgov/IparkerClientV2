namespace Iparker.Dwh.Core.Csomag;

/// <summary>A csomag tar.gz archívumának előállítása (BR-09a). A bájtokra épül a checksum (BR-30) és a csomagtár.</summary>
public interface ITarGzIro
{
    /// <summary>
    /// Elkészíti a tar.gz archívumot a memóriában: könyvtár nélkül, a fájlok jogosultsága <c>0440</c>, a sorrend a
    /// fájlnevek ordinális sorrendje.
    /// </summary>
    /// <param name="allomanyok">A <c>.dat</c> állományok és a napló (<see cref="CsomagAllomanyEllenorzes"/>).</param>
    /// <param name="idopont">Az archívumbeli fájlok módosítási ideje (a hívó <c>TimeProvider</c>-éből; BR-34).</param>
    /// <returns>A tar.gz bájtjai.</returns>
    /// <exception cref="ArgumentException">Az állománylista nem felel meg a BR-09a / BR-06a szabálynak.</exception>
    byte[] Ir(IReadOnlyList<CsomagAllomany> allomanyok, DateTimeOffset idopont);
}

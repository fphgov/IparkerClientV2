namespace Iparker.Dwh.Core.Hibakezeles;

/// <summary>
/// A feladó oldali lépés, ahonnan egy DWH-hiba után újra kell kezdeni (BR-64a, általános spec 3.7). A tagnevek betűre
/// egyeznek a <c>DwhHibakod.UjrakezdesiPont</c> oszlopban tárolt szöveggel (8.2): átnevezni nem szabad.
/// </summary>
public enum UjrakezdesiPont
{
    /// <summary>Szakrendszeri leválogatás (Data lake / SSIS ellenőrzés hibája, pl. 29, 58, 59, 203, 210).</summary>
    Levalogatas,

    /// <summary>Kiöntés: az állományok újra előállítása (vírus- és formátumellenőrzés hibája, pl. 20, 28, 31, 54).</summary>
    Kiontes,

    /// <summary>A napló előállítása (naplófájl alapú ellenőrzés hibája, pl. 16–19, 41).</summary>
    NaploElallitas,

    /// <summary>Tömörítés (metaadat és fájltípus ellenőrzés hibája, SOAP fault, pl. 13, 22, 34).</summary>
    Tomorites,
}

namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt lépései (FR-16), a futás sorrendjében. A tagnév a <c>WorkerAllapot.UtolsoKapcsolatteszt</c> JSON
/// <c>Nev</c> mezője (SPEC 8.2, 0.27): a webes modul ezt olvassa, ezért nem nevezhető át.
/// </summary>
public enum KapcsolattesztLepes
{
    /// <summary>Az IPARKER adatbázis.</summary>
    Adatbazis,

    /// <summary>A Deperson szolgáltatás HTTP-elérhetősége.</summary>
    Deperson,

    /// <summary>A DWH gateway: egy státuszlekérdezés egy ismert <c>documentId</c>-ra.</summary>
    Dwh,
}

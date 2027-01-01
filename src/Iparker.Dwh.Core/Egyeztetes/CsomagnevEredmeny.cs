namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// A <c>GetDocumentStatusByFilename</c> lekérdezés eredménye a csomagnévre (BR-58/1, BR-55, NY-19).
/// </summary>
public enum CsomagnevEredmeny
{
    /// <summary>A DWH ismeri a csomagot: a küldés beérkezett, az állapotát a státuszlekérdezés adja.</summary>
    Ismeri,

    /// <summary>A DWH nem ismeri a csomagot.</summary>
    NemIsmeri,

    /// <summary>A művelet nem érhető el, vagy a lekérdezés nem adott értékelhető választ.</summary>
    NemElerheto,
}

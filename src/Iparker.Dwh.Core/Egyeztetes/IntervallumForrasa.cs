namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// A DWH szerinti utolsó sikeres intervallum forrása (BR-58, FR-21).
/// </summary>
public enum IntervallumForrasa
{
    /// <summary>A DWH 203-as hibaüzenete (<c>Hibas ido intervallum az utolso sikeres intervallum (…)</c>).</summary>
    Hibauzenet203,

    /// <summary><c>GetDocumentStatusByFilename</c> lekérdezés (NY-19).</summary>
    CsomagnevLekerdezes,

    /// <summary>A DWH support közlése (csak kézi lánc-igazításnál, FR-21).</summary>
    SupportKozles,
}

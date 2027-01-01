namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>Egy ismert DWH <c>documentId</c> a kapcsolatteszthez (FR-16, 0.27).</summary>
/// <param name="KuldesLogId">A küldés, amelyhez tartozik.</param>
/// <param name="DocumentId">A <c>KuldesLog.UzenetAzonosito</c>.</param>
public sealed record IsmertDokumentum(int KuldesLogId, string DocumentId);

namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// Csak az a sor kell, amelyhez létezik kapcsolt sor: <c>EXISTS (SELECT 1 FROM KapcsoltTabla k
/// WHERE k.KapcsoltOszlop = t.SajatOszlop)</c>. A régi kliens <c>SELECT DISTINCT t.* … INNER JOIN</c>
/// formájának megfelelője (az <c>uzem</c> állományok, 6.1).
/// </summary>
public sealed record LetezikKapcsoltFeltetel(string KapcsoltTabla, string KapcsoltOszlop, string SajatOszlop) : SorFeltetel;

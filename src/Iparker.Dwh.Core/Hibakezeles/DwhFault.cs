using System.Text;

namespace Iparker.Dwh.Core.Hibakezeles;

/// <summary>
/// A DWH szöveges SOAP fault üzeneteinek felismerése (BR-60a, BR-60b). A <c>DWHFileService</c> a hibákat kód nélkül,
/// szövegként adja vissza; a szöveget a SOAP kliens (T-2.5) változatlanul adja át.
/// </summary>
public static class DwhFault
{
    // BR-60b, pontosítás (0.26): tartalmazás, mert a gateway körítést tehet a szöveg köré (a pontos forma: NY-19, T-2.5).
    private const string CsomagMarLetezikSzoveg = "csomag már létezik";

    /// <summary>„A csomag már létezik.”: a csomagnév már szerepel a DWH-ban (BR-14, BR-60b).</summary>
    /// <param name="faultSzoveg">A fault szövege.</param>
    /// <returns>
    /// <see langword="true"/>, ha a szöveg ezt a faultot jelzi (kis- és nagybetűtől és az ékezetek Unicode-felbontásától
    /// függetlenül).
    /// </returns>
    public static bool CsomagMarLetezik(string? faultSzoveg) =>
        faultSzoveg is not null
        && faultSzoveg.Normalize(NormalizationForm.FormC).Contains(CsomagMarLetezikSzoveg, StringComparison.OrdinalIgnoreCase);
}

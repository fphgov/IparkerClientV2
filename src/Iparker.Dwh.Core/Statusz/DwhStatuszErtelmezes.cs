using System.Globalization;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Statusz;

/// <summary>
/// A <c>GetDocumentStatus</c> válaszszövegének alapszintű értelmezése (SPEC 7.1: <c>"&lt;kód&gt;[: szöveg]"</c>,
/// BR-50a, BR-50a2). A 6-os átminősítés a hibanapló alapján (BR-63) és a szöveg további értelmezése a T-1.11-ben
/// (NY-02, NY-03, NY-22).
/// </summary>
public static class DwhStatuszErtelmezes
{
    /// <summary>
    /// A válasz kódja a <c>KuldesLog.FolyamatStatuszId</c>-hoz: 0, 6, 50, a DWH hibakódjai és a 60 (BR-50a) a saját
    /// kódjukra képződnek; minden más (helyi kód, a táblában nem szereplő kód, értelmezhetetlen szöveg) 999 (BR-50a2).
    /// </summary>
    /// <param name="szoveg">A nyers <c>status</c> szöveg.</param>
    public static int Kod(string? szoveg)
    {
        if (string.IsNullOrWhiteSpace(szoveg))
        {
            return Ismeretlen;
        }

        var kettospont = szoveg.IndexOf(':', StringComparison.Ordinal);
        var kodResz = (kettospont < 0 ? szoveg : szoveg[..kettospont]).Trim();
        if (!int.TryParse(kodResz, NumberStyles.None, CultureInfo.InvariantCulture, out var kod))
        {
            return Ismeretlen;
        }

        return kod is Feldolgozas or Sikeres or Figyelmeztetes || DwhHibasE(kod) ? kod : Ismeretlen;
    }
}

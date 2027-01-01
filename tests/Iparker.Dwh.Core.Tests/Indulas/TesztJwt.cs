using System.Text;

namespace Iparker.Dwh.Core.Tests.Indulas;

/// <summary>
/// Szintetikus JWT a tesztekhez, futás közben előállítva (a repóban nincs token alakú szöveg; NFR-10, gitleaks).
/// Az aláírás-rész tetszőleges: a kliens nem ellenőrzi.
/// </summary>
internal static class TesztJwt
{
    public static string Payloaddal(string payloadJson) =>
        $"{B64("{\"alg\":\"HS256\",\"typ\":\"JWT\"}")}.{B64(payloadJson)}.{B64("szintetikus-alairas")}";

    public static string Lejarattal(DateTimeOffset lejarat) =>
        Payloaddal($"{{\"sub\":\"szintetikus\",\"exp\":{lejarat.ToUnixTimeSeconds()}}}");

    public static string B64(string szoveg) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(szoveg)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

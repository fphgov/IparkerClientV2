using System.Text;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// Szintetikus JWT, futás közben előállítva (a repóban nincs token alakú szöveg; NFR-10, gitleaks).
/// </summary>
internal static class TesztJwt
{
    public static string Lejarattal(DateTimeOffset lejarat) =>
        $"{B64("{\"alg\":\"HS256\",\"typ\":\"JWT\"}")}.{B64($"{{\"sub\":\"szintetikus\",\"exp\":{lejarat.ToUnixTimeSeconds()}}}")}.{B64("szintetikus-alairas")}";

    private static string B64(string szoveg) =>
        Convert.ToBase64String(Encoding.UTF8.GetBytes(szoveg)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}

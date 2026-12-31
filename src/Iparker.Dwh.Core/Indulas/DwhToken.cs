using System.Text;
using System.Text.Json;

namespace Iparker.Dwh.Core.Indulas;

/// <summary>
/// A gateway token (JWT) lejárata (SPEC 7.1, FR-43): az <c>exp</c> mező a payloadból, aláírás-ellenőrzés nélkül (a tokent a
/// gateway ellenőrzi). A token titok (NFR-10): a hibaüzenet sem a tokent, sem a részeit nem tartalmazza.
/// </summary>
public static class DwhToken
{
    /// <summary>Kiolvassa a token lejáratát.</summary>
    /// <exception cref="FormatException">A token nem JWT, vagy a payloadjában nincs számként megadott <c>exp</c>.</exception>
    public static DateTimeOffset Lejarat(string token)
    {
        ArgumentNullException.ThrowIfNull(token);

        var reszek = token.Trim().Split('.');
        if (reszek.Length != 3 || reszek[1].Length == 0)
        {
            throw new FormatException("A token nem JWT (három, ponttal elválasztott rész kell).");
        }

        byte[] payload;
        try
        {
            payload = Base64Url(reszek[1]);
        }
        catch (FormatException ex)
        {
            throw new FormatException("A token payloadja nem base64url.", ex);
        }

        try
        {
            using var json = JsonDocument.Parse(payload);
            if (json.RootElement.ValueKind == JsonValueKind.Object
                && json.RootElement.TryGetProperty("exp", out var exp)
                && exp.ValueKind == JsonValueKind.Number
                && exp.TryGetDouble(out var masodperc)
                && masodperc is > 0 and < 253402300800)
            {
                return DateTimeOffset.FromUnixTimeSeconds((long)Math.Floor(masodperc));
            }
        }
        catch (JsonException ex)
        {
            throw new FormatException("A token payloadja nem JSON.", ex);
        }

        throw new FormatException("A token payloadjában nincs érvényes exp mező.");
    }

    /// <summary>A token állapota a lejárat és a figyelmeztetési küszöb szerint (FR-43).</summary>
    /// <param name="lejarat">A <see cref="Lejarat"/> eredménye.</param>
    /// <param name="most">A jelen.</param>
    /// <param name="figyelmeztetesNap">Ennyi nappal a lejárat előtt (vagy kevesebbel) már figyelmeztet.</param>
    public static TokenAllapot Allapot(DateTimeOffset lejarat, DateTimeOffset most, int figyelmeztetesNap)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(figyelmeztetesNap);

        var hatra = lejarat - most;
        if (hatra <= TimeSpan.Zero)
        {
            return TokenAllapot.Lejart;
        }

        return hatra <= TimeSpan.FromDays(figyelmeztetesNap) ? TokenAllapot.HamarosanLejar : TokenAllapot.Ervenyes;
    }

    /// <summary>A lejáratig hátralévő egész napok (lefelé kerekítve; lejárt tokennél 0).</summary>
    public static int HatralevoNapok(DateTimeOffset lejarat, DateTimeOffset most) =>
        lejarat <= most ? 0 : (int)Math.Floor((lejarat - most).TotalDays);

    private static byte[] Base64Url(string resz)
    {
        var szoveg = new StringBuilder(resz.Length + 3).Append(resz).Replace('-', '+').Replace('_', '/');
        switch (resz.Length % 4)
        {
            case 0:
                break;
            case 2:
                szoveg.Append("==");
                break;
            case 3:
                szoveg.Append('=');
                break;
            default:
                throw new FormatException("Érvénytelen base64url hossz.");
        }

        return Convert.FromBase64String(szoveg.ToString());
    }
}

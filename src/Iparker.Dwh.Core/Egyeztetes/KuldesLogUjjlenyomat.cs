using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Egy adatkör <c>KuldesLog</c>-sorainak ujjlenyomata a lánc-igazítás előnézetéhez (BR-59d, pontosítás 0.29): az
/// <c>Id</c>, az időszak, a <c>FolyamatStatuszId</c>, a <c>Checksum</c> és az <c>UzenetAzonosito</c> SHA-256 kivonata,
/// kisbetűs hexában. Ha bármelyik sor bármelyik mezője változik, vagy új sor jön, az ujjlenyomat eltér.
/// </summary>
public static class KuldesLogUjjlenyomat
{
    /// <summary>Az előnézet <c>EredmenyUzenet</c>-jének utolsó sorában az ujjlenyomat előtagja.</summary>
    public const string Elotag = "Ujjlenyomat: ";

    /// <summary>Kiszámolja az ujjlenyomatot; a sorrend nem számít.</summary>
    /// <param name="kuldesek">Az adatkör összes küldése.</param>
    public static string Szamol(IEnumerable<KuldesAllapot> kuldesek)
    {
        ArgumentNullException.ThrowIfNull(kuldesek);
        var sb = new StringBuilder();
        foreach (var k in kuldesek.OrderBy(k => k.KuldesLogId))
        {
            // A mezők elválasztója a \u001f (unit separator), a soroké a \n: egyik sem fordulhat elő a mezőkben.
            sb.Append(CultureInfo.InvariantCulture, $"{k.KuldesLogId}\u001f{k.Idoszak.Tol:yyyyMMdd}\u001f{k.Idoszak.Ig:yyyyMMdd}\u001f{k.FolyamatStatuszId}\u001f{k.Checksum}\u001f{k.UzenetAzonosito}\n");
        }

        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(sb.ToString())));
    }

    /// <summary>Az ujjlenyomat kiolvasása az előnézet <c>EredmenyUzenet</c>-jéből: az utolsó, előtaggal kezdődő sor.</summary>
    /// <param name="eredmenyUzenet">Az előnézet feladatának eredményüzenete.</param>
    /// <returns>Az ujjlenyomat, vagy <see langword="null"/>, ha nincs benne.</returns>
    public static string? Kiolvas(string? eredmenyUzenet)
    {
        if (string.IsNullOrEmpty(eredmenyUzenet))
        {
            return null;
        }

        var sor = eredmenyUzenet.Split('\n').Select(s => s.TrimEnd('\r')).LastOrDefault(s => s.StartsWith(Elotag, StringComparison.Ordinal));
        var ertek = sor?[Elotag.Length..].Trim();
        return string.IsNullOrEmpty(ertek) ? null : ertek;
    }
}

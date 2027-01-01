using System.Diagnostics.CodeAnalysis;
using System.Security.Cryptography;
using System.Text;

namespace Iparker.Dwh.Core.Lanc;

/// <summary>
/// A checksum-lánc (BR-30 – BR-33b, BR-21, BR-22). A viselkedés a régi kliensé (<c>BasePackage.cs</c>): az előző
/// checksum az adatkör utolsó sikeres küldésének <c>KuldesLog.Checksum</c> értéke, amely üres küldésnél is ki van
/// töltve, mert az üres küldés az előző értéket viszi tovább (BR-22). Egy eltérés van: előző checksum hiányában a
/// lánckezdő az előtag, nem előtag nélküli MD5 (BR-31, R-11).
/// </summary>
public static class ChecksumLanc
{
    /// <summary>
    /// A lánckezdő és a lánc-újraindítás előző checksumja: az üres bájtsor MD5-je (BR-31, BR-33).
    /// </summary>
    public const string LancKezdo = "d41d8cd98f00b204e9800998ecf8427e";

    private const int ChecksumHossz = 32;

    /// <summary>
    /// <c>lowercase_hex(MD5(ascii(elozoChecksum) ‖ csomagBajtok))</c>, az előző checksum után sorvégjel nélkül (BR-30).
    /// </summary>
    /// <param name="elozoChecksum">Az előző checksum: 32 kisbetűs hexadecimális karakter.</param>
    /// <param name="csomagBajtok">A <c>.tar.gz</c> tartalma.</param>
    [SuppressMessage(
        "Security",
        "CA5351:Do Not Use Broken Cryptographic Algorithms",
        Justification = "Az MD5-öt a DWH-protokoll írja elő a lánc azonosítására (BR-30), nem biztonsági célra.")]
    public static string Szamol(string elozoChecksum, ReadOnlySpan<byte> csomagBajtok)
    {
        Ellenoriz(elozoChecksum, nameof(elozoChecksum));

        using var md5 = IncrementalHash.CreateHash(HashAlgorithmName.MD5);
        md5.AppendData(Encoding.ASCII.GetBytes(elozoChecksum));
        md5.AppendData(csomagBajtok);
        return Convert.ToHexStringLower(md5.GetHashAndReset());
    }

    /// <summary>
    /// Egy küldés checksumjai (BR-21, BR-22, BR-30 – BR-33).
    /// </summary>
    /// <param name="elozoChecksum">
    /// Az adatkör utolsó sikeres (50 vagy 6) küldésének <c>KuldesLog.Checksum</c> értéke; <see langword="null"/>, ha
    /// nincs ilyen küldés.
    /// </param>
    /// <param name="csomagBajtok">A <c>.tar.gz</c> tartalma; üres csomagnál <see langword="null"/> (nincs tar.gz).</param>
    /// <param name="lancUjrainditas">
    /// Lánc-újraindítás (FR-14): nem üres csomagnál az előtag a <see cref="LancKezdo"/>; üres csomagra nem hat, mint a
    /// régi kliensben.
    /// </param>
    public static KuldesChecksum Kuldes(string? elozoChecksum, byte[]? csomagBajtok, bool lancUjrainditas)
    {
        if (elozoChecksum is not null)
        {
            Ellenoriz(elozoChecksum, nameof(elozoChecksum));
        }

        if (csomagBajtok is null)
        {
            // Üres csomag: a DWH-nak nem megy checksum, a lánc nem lép (BR-21, BR-22).
            return new KuldesChecksum(Dwh: null, KuldesLog: elozoChecksum);
        }

        var elotag = lancUjrainditas || elozoChecksum is null ? LancKezdo : elozoChecksum;
        var checksum = Szamol(elotag, csomagBajtok);
        return new KuldesChecksum(Dwh: checksum, KuldesLog: checksum);
    }

    private static void Ellenoriz(string checksum, string parameterNev)
    {
        ArgumentNullException.ThrowIfNull(checksum, parameterNev);

        if (checksum.Length != ChecksumHossz || !checksum.All(char.IsAsciiHexDigitLower))
        {
            throw new ArgumentException(
                "A checksum 32 kisbetűs hexadecimális karakter kell legyen (BR-30).",
                parameterNev);
        }
    }
}

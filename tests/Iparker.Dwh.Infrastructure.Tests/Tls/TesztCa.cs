using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace Iparker.Dwh.Infrastructure.Tests.Tls;

/// <summary>Saját, szintetikus tesztlánc (gyökér → köztes → levél) RSA vagy ECDSA kulccsal.</summary>
internal static class TesztCa
{
    public static readonly DateTimeOffset Most = new(2026, 12, 31, 12, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Kezdet = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
    public static readonly DateTimeOffset Veg = new(2027, 6, 30, 0, 0, 0, TimeSpan.Zero);

    public static X509Certificate2 Gyoker(string nev, bool ecdsa = false)
    {
        var keres = Keres(nev, ecdsa, out _);
        keres.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, false, 0, true));
        keres.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        keres.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(keres.PublicKey, false));
        return keres.CreateSelfSigned(Kezdet, Veg);
    }

    public static X509Certificate2 Koztes(string nev, X509Certificate2 kibocsato, bool ecdsa = false)
    {
        var keres = Keres(nev, ecdsa, out var kulcs);
        keres.CertificateExtensions.Add(new X509BasicConstraintsExtension(true, true, 0, true));
        keres.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.KeyCertSign | X509KeyUsageFlags.CrlSign, true));
        keres.CertificateExtensions.Add(new X509SubjectKeyIdentifierExtension(keres.PublicKey, false));
        keres.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(kibocsato, true, false));
        using var tanusitvany = keres.Create(kibocsato, Kezdet, Veg, Sorszam());
        return Kulccsal(tanusitvany, kulcs);
    }

    public static X509Certificate2 Level(
        string host,
        X509Certificate2 kibocsato,
        bool ecdsa = false,
        DateTimeOffset? kezdet = null,
        DateTimeOffset? veg = null,
        string eku = "1.3.6.1.5.5.7.3.1")
    {
        var keres = Keres(host, ecdsa, out var kulcs);
        keres.CertificateExtensions.Add(new X509BasicConstraintsExtension(false, false, 0, false));
        keres.CertificateExtensions.Add(new X509KeyUsageExtension(X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, false));
        keres.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension([new Oid(eku)], false));
        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName(host);
        keres.CertificateExtensions.Add(san.Build());
        keres.CertificateExtensions.Add(X509AuthorityKeyIdentifierExtension.CreateFromCertificate(kibocsato, true, false));
        using var tanusitvany = keres.Create(kibocsato, kezdet ?? Kezdet, veg ?? Veg, Sorszam());
        return Kulccsal(tanusitvany, kulcs);
    }

    /// <summary>A privát kulcsos tanúsítvány PFX-en át, hogy Windowson az <c>SslStream</c> szerver is használhassa.</summary>
    public static X509Certificate2 Szervernek(X509Certificate2 tanusitvany) =>
        X509CertificateLoader.LoadPkcs12(tanusitvany.Export(X509ContentType.Pfx), null);

    private static CertificateRequest Keres(string nev, bool ecdsa, out AsymmetricAlgorithm kulcs)
    {
        var alany = new X500DistinguishedName("CN=" + nev + ", O=Iparker teszt");
        if (ecdsa)
        {
            var ec = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            kulcs = ec;
            return new CertificateRequest(alany, ec, HashAlgorithmName.SHA256);
        }

        var rsa = RSA.Create(2048);
        kulcs = rsa;
        return new CertificateRequest(alany, rsa, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
    }

    private static X509Certificate2 Kulccsal(X509Certificate2 tanusitvany, AsymmetricAlgorithm kulcs) => kulcs switch
    {
        RSA rsa => tanusitvany.CopyWithPrivateKey(rsa),
        ECDsa ec => tanusitvany.CopyWithPrivateKey(ec),
        _ => throw new ArgumentOutOfRangeException(nameof(kulcs)),
    };

    private static byte[] Sorszam() => RandomNumberGenerator.GetBytes(16);
}

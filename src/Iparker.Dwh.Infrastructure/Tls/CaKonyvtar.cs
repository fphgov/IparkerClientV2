using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;

namespace Iparker.Dwh.Infrastructure.Tls;

/// <summary>
/// A gateway megbízható CA-tanúsítványai a <c>Dwh:Tls:CaKonyvtar</c> könyvtárból (BR-65b, BR-65c). A KKSzB fájljai
/// változatlanul bemásolhatók: <c>.crt</c>, <c>.cer</c>, <c>.pem</c>, PEM vagy DER tartalommal, egy PEM-ben több
/// tanúsítvány is lehet. Az önaláírt tanúsítvány gyökér, a többi köztes. A csere a worker újraindításával történik.
/// </summary>
public sealed class CaKonyvtar
{
    private static readonly string[] _kiterjesztesek = [".crt", ".cer", ".pem"];

    private CaKonyvtar(
        X509Certificate2Collection gyokerek,
        X509Certificate2Collection koztesek,
        IReadOnlyList<string> betoltott,
        IReadOnlyList<string> kihagyott)
    {
        Gyokerek = gyokerek;
        Koztesek = koztesek;
        BetoltottFajlok = betoltott;
        KihagyottFajlok = kihagyott;
    }

    /// <summary>Az önaláírt (gyökér) tanúsítványok: a megbízhatósági lánc horgonyai.</summary>
    public X509Certificate2Collection Gyokerek { get; }

    /// <summary>A köztes tanúsítványok: a láncépítés kiegészítő tára.</summary>
    public X509Certificate2Collection Koztesek { get; }

    /// <summary>A betöltött fájlok neve (induláskori naplózáshoz).</summary>
    public IReadOnlyList<string> BetoltottFajlok { get; }

    /// <summary>A nem tanúsítvány kiterjesztésű, kihagyott fájlok neve.</summary>
    public IReadOnlyList<string> KihagyottFajlok { get; }

    /// <summary>Betölti a könyvtárat.</summary>
    /// <param name="konyvtar">A könyvtár útvonala.</param>
    /// <exception cref="InvalidOperationException">
    /// A könyvtár nem létezik, nincs benne tanúsítvány, egy fájl nem olvasható tanúsítványként, vagy nincs gyökér.
    /// </exception>
    public static CaKonyvtar Betolt(string konyvtar)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(konyvtar);
        if (!Directory.Exists(konyvtar))
        {
            throw new InvalidOperationException($"A gateway CA-könyvtára nem létezik: {konyvtar} (Dwh:Tls:CaKonyvtar, BR-65b).");
        }

        var gyokerek = new X509Certificate2Collection();
        var koztesek = new X509Certificate2Collection();
        var betoltott = new List<string>();
        var kihagyott = new List<string>();

        foreach (var fajl in Directory.EnumerateFiles(konyvtar).Order(StringComparer.Ordinal))
        {
            var nev = Path.GetFileName(fajl);
            if (!_kiterjesztesek.Contains(Path.GetExtension(fajl).ToLowerInvariant()))
            {
                kihagyott.Add(nev);
                continue;
            }

            foreach (var tanusitvany in Olvas(fajl, nev))
            {
                (Onalairt(tanusitvany) ? gyokerek : koztesek).Add(tanusitvany);
            }

            betoltott.Add(nev);
        }

        if (betoltott.Count == 0)
        {
            throw new InvalidOperationException($"A gateway CA-könyvtárában nincs tanúsítványfájl (.crt, .cer, .pem): {konyvtar} (BR-65b).");
        }

        if (gyokerek.Count == 0)
        {
            throw new InvalidOperationException(
                $"A gateway CA-könyvtárában nincs gyökértanúsítvány (csak köztes): {konyvtar}. A KKSzB gyökértanúsítványát is be kell másolni (BR-65b).");
        }

        return new CaKonyvtar(gyokerek, koztesek, betoltott, kihagyott);
    }

    private static X509Certificate2Collection Olvas(string fajl, string nev)
    {
        var bajtok = File.ReadAllBytes(fajl);
        try
        {
            var gyujtemeny = new X509Certificate2Collection();
            var szoveg = Encoding.ASCII.GetString(bajtok);
            if (szoveg.Contains("-----BEGIN CERTIFICATE-----", StringComparison.Ordinal))
            {
                gyujtemeny.ImportFromPem(szoveg);
            }
            else
            {
                gyujtemeny.Add(X509CertificateLoader.LoadCertificate(bajtok));
            }

            return gyujtemeny;
        }
        catch (CryptographicException e)
        {
            throw new InvalidOperationException($"A gateway CA-könyvtárának {nev} fájlja nem olvasható tanúsítványként (PEM vagy DER kell).", e);
        }
    }

    private static bool Onalairt(X509Certificate2 tanusitvany) =>
        tanusitvany.SubjectName.RawData.AsSpan().SequenceEqual(tanusitvany.IssuerName.RawData);
}

using System.Globalization;
using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using Iparker.Dwh.Core.Tls;

namespace Iparker.Dwh.Infrastructure.Tls;

/// <summary>
/// A gateway szervertanúsítványának ellenőrzése a CA-könyvtár gyökereivel (BR-65a – BR-65e, NFR-12, R-05). Saját lánc
/// épül <see cref="X509ChainTrustMode.CustomRootTrust"/>-tal: a rendszer trust store-ja nem számít, pinning nincs, RSA és
/// ECDSA is elfogadott. Visszavonás-ellenőrzés és tanúsítvány-letöltés nincs (döntés 2026-12-31); a lánc és a név
/// ellenőrzése kötelező, kikapcsolni nem lehet.
/// </summary>
public sealed class GatewayTanusitvanyEllenorzo
{
    private static readonly Oid _szerverHitelesites = new("1.3.6.1.5.5.7.3.1");

    private readonly CaKonyvtar _caKonyvtar;
    private readonly TimeProvider _ido;
    private volatile TlsEllenorzes? _utolso;

    public GatewayTanusitvanyEllenorzo(CaKonyvtar caKonyvtar, TimeProvider ido)
    {
        ArgumentNullException.ThrowIfNull(caKonyvtar);
        ArgumentNullException.ThrowIfNull(ido);
        _caKonyvtar = caKonyvtar;
        _ido = ido;
    }

    /// <summary>
    /// Az utolsó ellenőrzés eredménye. A callback csak igaz/hamis értéket adhat vissza; elutasításnál a hívó ebből képzi a
    /// <see cref="TlsHibaException"/>-t, siker esetén ebből rögzíti a tanúsítvány adatait (BR-65d).
    /// </summary>
    public TlsEllenorzes? UtolsoEredmeny => _utolso;

    /// <summary>Callback a <c>HttpClientHandler.ServerCertificateCustomValidationCallback</c>-hez.</summary>
    /// <param name="keres">A kérés (a hibaüzenetben szereplő host).</param>
    /// <param name="tanusitvany">A szerver tanúsítványa.</param>
    /// <param name="lanc">A szerver által küldött lánc.</param>
    /// <param name="hibak">A keretrendszer jelzései (a név ellenőrzése innen jön).</param>
    public bool HttpCallback(HttpRequestMessage keres, X509Certificate2? tanusitvany, X509Chain? lanc, SslPolicyErrors hibak)
    {
        ArgumentNullException.ThrowIfNull(keres);
        return Callback(keres.RequestUri?.Host ?? string.Empty, tanusitvany, lanc, hibak);
    }

    /// <summary>Callback az <c>SslStream</c>-hez (<see cref="RemoteCertificateValidationCallback"/>), adott hosthoz.</summary>
    /// <param name="host">A hívott host.</param>
    public RemoteCertificateValidationCallback SslCallback(string host) =>
        (_, tanusitvany, lanc, hibak) => Callback(host, tanusitvany as X509Certificate2, lanc, hibak);

    /// <summary>Ellenőrzi a tanúsítványt.</summary>
    /// <param name="tanusitvany">A szerver (levél) tanúsítványa.</param>
    /// <param name="kapottLanc">A szerver által küldött lánc; a köztes elemei a láncépítéshez kerülnek.</param>
    /// <param name="hibak">A keretrendszer jelzései; a rendszer-lánc hibáit figyelmen kívül hagyja, a névhibát nem.</param>
    /// <param name="host">A hívott host (az üzenethez).</param>
    public TlsEllenorzes Ellenoriz(X509Certificate2? tanusitvany, X509Chain? kapottLanc, SslPolicyErrors hibak, string host)
    {
        if (tanusitvany is null || hibak.HasFlag(SslPolicyErrors.RemoteCertificateNotAvailable))
        {
            return new TlsEllenorzes.Hibas(TlsHibaOka.NincsTanusitvany, $"A gateway ({host}) nem küldött tanúsítványt.");
        }

        using var lanc = new X509Chain();
        var szabaly = lanc.ChainPolicy;
        szabaly.TrustMode = X509ChainTrustMode.CustomRootTrust;
        szabaly.CustomTrustStore.AddRange(_caKonyvtar.Gyokerek);
        szabaly.ExtraStore.AddRange(_caKonyvtar.Koztesek);
        if (kapottLanc is not null)
        {
            foreach (var elem in kapottLanc.ChainElements)
            {
                szabaly.ExtraStore.Add(elem.Certificate);
            }
        }

        szabaly.RevocationMode = X509RevocationMode.NoCheck;
        szabaly.DisableCertificateDownloads = true;
        szabaly.VerificationTimeIgnored = false;
        szabaly.VerificationTime = _ido.GetUtcNow().UtcDateTime;
        szabaly.ApplicationPolicy.Add(_szerverHitelesites);

        var rendben = lanc.Build(tanusitvany);
        var allapot = lanc.ChainStatus.Aggregate(X509ChainStatusFlags.NoError, (f, s) => f | s.Status);

        if (!rendben || allapot != X509ChainStatusFlags.NoError)
        {
            return LancHiba(lanc, allapot, tanusitvany);
        }

        if (hibak.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch))
        {
            return new TlsEllenorzes.Hibas(
                TlsHibaOka.NevElteres,
                $"Névhiba: a gateway tanúsítványa nem a(z) {host} címre szól (alany: {tanusitvany.Subject}).");
        }

        var gyoker = lanc.ChainElements[^1].Certificate;
        return new TlsEllenorzes.Ervenyes(new TanusitvanyInfo(
            tanusitvany.Subject,
            tanusitvany.Issuer,
            gyoker.Subject,
            Algoritmus(tanusitvany),
            new DateTimeOffset(tanusitvany.NotBefore.ToUniversalTime()),
            new DateTimeOffset(tanusitvany.NotAfter.ToUniversalTime())));
    }

    private static TlsEllenorzes.Hibas LancHiba(X509Chain lanc, X509ChainStatusFlags allapot, X509Certificate2 tanusitvany)
    {
        if ((allapot & (X509ChainStatusFlags.UntrustedRoot | X509ChainStatusFlags.PartialChain)) != 0)
        {
            var legfelso = lanc.ChainElements.Count > 0 ? lanc.ChainElements[^1].Certificate : tanusitvany;
            var ismeretlen = allapot.HasFlag(X509ChainStatusFlags.PartialChain) ? legfelso.Issuer : legfelso.Subject;
            var uzenet = $"Ismeretlen gyökér: {ismeretlen}. A lánc nem vezet a CA-könyvtár egyik gyökeréhez sem; a KKSzB új "
                + "gyökér- és köztes tanúsítványát a Dwh:Tls:CaKonyvtar könyvtárba kell másolni (BR-65b).";
            return new TlsEllenorzes.Hibas(TlsHibaOka.IsmeretlenGyoker, uzenet);
        }

        if (allapot.HasFlag(X509ChainStatusFlags.NotTimeValid))
        {
            var lejart = lanc.ChainElements
                .FirstOrDefault(e => e.ChainElementStatus.Any(s => s.Status.HasFlag(X509ChainStatusFlags.NotTimeValid)))
                ?.Certificate ?? tanusitvany;
            var uzenet = string.Create(
                CultureInfo.InvariantCulture,
                $"Lejárt vagy még nem érvényes tanúsítvány: {lejart.Subject} (érvényes: {lejart.NotBefore.ToUniversalTime():yyyy-MM-dd HH:mm} – {lejart.NotAfter.ToUniversalTime():yyyy-MM-dd HH:mm} UTC).");
            return new TlsEllenorzes.Hibas(TlsHibaOka.Lejart, uzenet);
        }

        var okok = string.Join(", ", lanc.ChainStatus.Select(s => s.Status.ToString()).Distinct(StringComparer.Ordinal));
        return new TlsEllenorzes.Hibas(TlsHibaOka.EgyebLanc, $"A gateway tanúsítványlánca hibás: {okok} (alany: {tanusitvany.Subject}).");
    }

    private static string Algoritmus(X509Certificate2 tanusitvany)
    {
        using var rsa = tanusitvany.GetRSAPublicKey();
        if (rsa is not null)
        {
            return string.Create(CultureInfo.InvariantCulture, $"RSA {rsa.KeySize}");
        }

        using var ecdsa = tanusitvany.GetECDsaPublicKey();
        if (ecdsa is not null)
        {
            return string.Create(CultureInfo.InvariantCulture, $"ECDSA {ecdsa.KeySize}");
        }

        return tanusitvany.PublicKey.Oid.FriendlyName ?? tanusitvany.PublicKey.Oid.Value ?? "ismeretlen";
    }

    private bool Callback(string host, X509Certificate2? tanusitvany, X509Chain? lanc, SslPolicyErrors hibak)
    {
        var eredmeny = Ellenoriz(tanusitvany, lanc, hibak, host);
        _utolso = eredmeny;
        return eredmeny is TlsEllenorzes.Ervenyes;
    }
}

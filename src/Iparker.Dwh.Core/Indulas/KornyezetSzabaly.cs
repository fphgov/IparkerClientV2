namespace Iparker.Dwh.Core.Indulas;

/// <summary>
/// A környezet és a DWH-végpont egyezése (NFR-05, SPEC 4, D-05, R-04): a <c>Dwh:Kornyezet</c> értékéhez egyetlen gateway
/// host tartozik. A host pontos egyezését nézi, nem részszöveget: a <c>gw.kkszb</c> az integrációs sík nevében is benne van.
/// </summary>
public static class KornyezetSzabaly
{
    /// <summary>A teszt környezet értéke.</summary>
    public const string Teszt = "TESZT";

    /// <summary>Az éles környezet értéke.</summary>
    public const string Eles = "ELES";

    /// <summary>A teszt környezet gateway-hostja (integrációs sík, SPEC 4).</summary>
    public const string TesztHost = "gw.int-kkszb.gov.hu";

    /// <summary>Az éles gateway hostja (SPEC 4).</summary>
    public const string ElesHost = "gw.kkszb.gov.hu";

    /// <summary>
    /// Ellenőrzi az egyezést. Fejlesztői környezetben a <see cref="Teszt"/> loopback címet (a WireMock-os fake, SPEC 15.4)
    /// is elfogad; az <see cref="Eles"/> soha.
    /// </summary>
    /// <param name="kornyezet">A <c>Dwh:Kornyezet</c> értéke.</param>
    /// <param name="endpoint">A <c>Dwh:Endpoint</c> értéke.</param>
    /// <param name="fejlesztes">A host <c>Development</c> környezetben fut.</param>
    /// <returns>A hiba leírása (érték nélkül, csak a kulcsokkal), vagy <see langword="null"/>, ha egyeznek.</returns>
    public static string? Hiba(string kornyezet, Uri endpoint, bool fejlesztes)
    {
        ArgumentNullException.ThrowIfNull(endpoint);

        if (!endpoint.IsAbsoluteUri || endpoint.Scheme != Uri.UriSchemeHttps)
        {
            return "Dwh:Endpoint: abszolút https cím kell.";
        }

        var host = endpoint.IdnHost;
        return kornyezet switch
        {
            Eles when Egyezik(host, ElesHost) => null,
            Eles => $"Dwh:Kornyezet és Dwh:Endpoint eltér: {Eles} környezethez csak a(z) {ElesHost} host tartozhat (NFR-05).",
            Teszt when Egyezik(host, TesztHost) || (fejlesztes && endpoint.IsLoopback) => null,
            Teszt => $"Dwh:Kornyezet és Dwh:Endpoint eltér: {Teszt} környezethez csak a(z) {TesztHost} host tartozhat"
                + " (fejlesztői környezetben loopback cím is, NFR-05).",
            _ => $"Dwh:Kornyezet: {Teszt} vagy {Eles} kell.",
        };
    }

    private static bool Egyezik(string host, string vart) =>
        string.Equals(host.TrimEnd('.'), vart, StringComparison.OrdinalIgnoreCase);
}

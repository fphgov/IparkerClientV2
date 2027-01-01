using System.Globalization;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;

namespace Iparker.Dwh.Infrastructure.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt Deperson-lépése (FR-16, 0.27): egyszerű HTTP-elérhetőség. <c>GET</c> a <c>Deperson:BaseUrl</c>-re;
/// bármilyen HTTP-válasz (a 404 és az 5xx is) azt jelenti, hogy a szolgáltatás elérhető, a hálózati vagy TLS-hiba azt,
/// hogy nem. Adatot nem küld, deperszonalizálást nem végez; a verzió nem kérdezhető le (NY-21).
/// </summary>
/// <param name="httpClient">A HTTP-kliens (időkorlát nélkül; az időkorlátot a kapcsolatteszt adja).</param>
/// <param name="beallitasok">A Deperson beállításai.</param>
public sealed class HttpDepersonProba(HttpClient httpClient, DepersonBeallitasok beallitasok) : IKapcsolatProba
{
    private readonly HttpClient _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
    private readonly DepersonBeallitasok _beallitasok = beallitasok ?? throw new ArgumentNullException(nameof(beallitasok));

    public KapcsolattesztLepes Lepes => KapcsolattesztLepes.Deperson;

    public async Task<ProbaEredmeny> ProbaAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var valasz = await _httpClient.GetAsync(_beallitasok.BaseUrl, HttpCompletionOption.ResponseHeadersRead, cancellationToken)
                .ConfigureAwait(false);
            return ProbaEredmeny.Ok(string.Create(CultureInfo.InvariantCulture, $"A Deperson elérhető (HTTP {(int)valasz.StatusCode})."));
        }
        catch (HttpRequestException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // Az ok a hiba fajtája (pl. ConnectionError, SecureConnectionError); a kivétel szövege nem kerül ki.
            return ProbaEredmeny.Hiba($"A Deperson nem érhető el ({ex.HttpRequestError}).");
        }
    }
}

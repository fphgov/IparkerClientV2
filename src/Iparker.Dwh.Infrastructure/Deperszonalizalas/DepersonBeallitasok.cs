namespace Iparker.Dwh.Infrastructure.Deperszonalizalas;

/// <summary>
/// A Deperson-kliens beállításai (SPEC 10: <c>Deperson:BaseUrl</c>, <c>Deperson:IdokorlatMp</c>). A konfigurációból
/// kötés és a <c>ValidateOnStart</c> a Worker dolga (T-3.x).
/// </summary>
public sealed record DepersonBeallitasok
{
    /// <summary>Létrehozza és ellenőrzi a beállításokat.</summary>
    /// <param name="baseUrl">A szolgáltatás abszolút http(s) címe (pl. <c>http://deperson:5001</c>).</param>
    /// <param name="idokorlat">Egy hívás időkorlátja; pozitív.</param>
    public DepersonBeallitasok(Uri baseUrl, TimeSpan idokorlat)
    {
        ArgumentNullException.ThrowIfNull(baseUrl);
        if (!baseUrl.IsAbsoluteUri || (baseUrl.Scheme != Uri.UriSchemeHttp && baseUrl.Scheme != Uri.UriSchemeHttps))
        {
            throw new ArgumentException("A Deperson címe abszolút http(s) cím kell legyen.", nameof(baseUrl));
        }

        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(idokorlat, TimeSpan.Zero);

        BaseUrl = baseUrl;
        Idokorlat = idokorlat;
    }

    /// <summary>Az alapértelmezett időkorlát (7.2).</summary>
    public static TimeSpan AlapIdokorlat { get; } = TimeSpan.FromSeconds(120);

    /// <summary>A szolgáltatás címe.</summary>
    public Uri BaseUrl { get; }

    /// <summary>Egy hívás időkorlátja.</summary>
    public TimeSpan Idokorlat { get; }
}

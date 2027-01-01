using Iparker.Dwh.Worker.Beallitasok;

namespace Iparker.Dwh.Worker.Szivveres;

/// <summary>
/// A <c>health</c> parancssori argumentum (SPEC 9.4/7, 0.23): lekérdezi a futó worker <c>/health</c> végpontját a
/// loopback címen. A konténer image-ében nincs HTTP-kliens (<c>curl</c>), ezért a Docker <c>HEALTHCHECK</c> ezt hívja.
/// </summary>
internal static class HealthProba
{
    /// <summary>A parancssori argumentum.</summary>
    public const string Argumentum = "health";

    /// <summary>Kilépési kód egészséges állapotnál.</summary>
    public const int Egeszseges = 0;

    /// <summary>Kilépési kód, ha a worker nem egészséges vagy nem érhető el (a Docker <c>HEALTHCHECK</c> szerint 1).</summary>
    public const int NemEgeszseges = 1;

    /// <summary>A lekérdezés időkorlátja.</summary>
    public static readonly TimeSpan Idokorlat = TimeSpan.FromSeconds(5);

    /// <summary>Igaz, ha a program a <c>health</c> argumentummal indult.</summary>
    public static bool Kert(string[] args) => args is [var elso, ..] && string.Equals(elso, Argumentum, StringComparison.OrdinalIgnoreCase);

    /// <summary>Lekérdezi a végpontot; az eredményt egy sorban a <paramref name="kimenet"/>-re írja.</summary>
    /// <param name="configuration">A worker konfigurációja (a <c>Health:Port</c> miatt).</param>
    /// <param name="kimenet">A kimenet (a Docker a health-állapot mellett megjeleníti).</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    public static async Task<int> FuttatAsync(IConfiguration configuration, TextWriter kimenet, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        ArgumentNullException.ThrowIfNull(kimenet);

        var port = configuration.GetValue($"{HealthOptions.Szekcio}:{nameof(HealthOptions.Port)}", HealthOptions.AlapPort);
        var cim = new Uri($"http://127.0.0.1:{port}{WorkerHost.HealthUtvonal}");
        using var kliens = new HttpClient { Timeout = Idokorlat };
        try
        {
            using var valasz = await kliens.GetAsync(cim, cancellationToken).ConfigureAwait(false);
            var allapot = await valasz.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            await kimenet.WriteLineAsync($"{cim}: {(int)valasz.StatusCode} {allapot}").ConfigureAwait(false);
            return valasz.IsSuccessStatusCode ? Egeszseges : NemEgeszseges;
        }
        catch (Exception ex) when ((ex is HttpRequestException or TaskCanceledException) && !cancellationToken.IsCancellationRequested)
        {
            await kimenet.WriteLineAsync($"{cim}: nem érhető el ({ex.GetType().Name})").ConfigureAwait(false);
            return NemEgeszseges;
        }
    }
}

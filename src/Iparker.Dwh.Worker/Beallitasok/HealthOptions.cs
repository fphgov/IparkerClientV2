using System.ComponentModel.DataAnnotations;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A <c>/health</c> végpont beállításai (SPEC 9.4/7, 10: <c>Health:*</c>, 0.23).</summary>
public sealed class HealthOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Health";

    /// <summary>Az alapértelmezett port.</summary>
    public const int AlapPort = 8080;

    /// <summary>A port, amelyen a végpont csak a loopback címen (<c>127.0.0.1</c>) figyel (NFR-13).</summary>
    [Range(1, 65535)]
    public int Port { get; set; } = AlapPort;
}

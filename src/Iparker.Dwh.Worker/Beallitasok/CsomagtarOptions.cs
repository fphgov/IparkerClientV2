using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A csomagtár beállításai (SPEC 10: <c>Csomagtar:*</c>, D-11, NY-14).</summary>
public sealed class CsomagtarOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Csomagtar";

    /// <summary>A csomagok megőrzési ideje napban.</summary>
    [Range(1, 36500)]
    public int MegorzesNap { get; set; } = 365;
}

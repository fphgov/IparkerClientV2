using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>Az IPARKER adatbázis kapcsolati karakterlánca (SPEC 10: <c>ConnectionStrings:Iparker</c>). Titok (NFR-10).</summary>
public sealed class AdatbazisOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "ConnectionStrings";

    /// <summary>A kapcsolati karakterlánc; nem kerülhet naplóba, hibaüzenetbe (NFR-10, NFR-30).</summary>
    [Required]
    public string Iparker { get; set; } = string.Empty;
}

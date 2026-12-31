using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A TLS beállításai (SPEC 10: <c>Dwh:Tls:*</c>).</summary>
public sealed class DwhTlsOptions
{
    /// <summary>A gateway CA-tanúsítványainak könyvtára (BR-65b); a betöltése induláskor a T-3.3-ban.</summary>
    [Required]
    public string CaKonyvtar { get; set; } = string.Empty;
}

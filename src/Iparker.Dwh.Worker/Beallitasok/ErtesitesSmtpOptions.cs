using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Iparker.Dwh.Infrastructure.Ertesites;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A relay (SPEC 10: <c>Ertesites:Smtp:*</c>).</summary>
public sealed class ErtesitesSmtpOptions
{
    /// <summary>A relay hostja.</summary>
    [Required]
    public string Host { get; set; } = string.Empty;

    /// <summary>A relay portja.</summary>
    public int Port { get; set; } = ErtesitesBeallitasok.AlapPort;

    /// <summary>A feladó címe.</summary>
    [Required]
    public string Felado { get; set; } = string.Empty;
}

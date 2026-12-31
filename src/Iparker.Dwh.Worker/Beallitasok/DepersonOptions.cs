using System.ComponentModel.DataAnnotations;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>A Deperson-kliens beállításai (SPEC 10: <c>Deperson:*</c>); a szabályok a <see cref="DepersonBeallitasok"/>-ban.</summary>
public sealed class DepersonOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Deperson";

    /// <summary>A szolgáltatás címe (abszolút http(s)).</summary>
    [Required]
    public string BaseUrl { get; set; } = string.Empty;

    /// <summary>Egy hívás időkorlátja másodpercben.</summary>
    public int IdokorlatMp { get; set; } = (int)DepersonBeallitasok.AlapIdokorlat.TotalSeconds;

    internal static ValidateOptionsResult Kiegeszito(DepersonOptions o) =>
        BeallitasEllenorzes.Ellenoriz("Deperson", () => o.Beallitasok());

    /// <summary>Az Infrastructure beállításai; érvénytelen értéknél <see cref="ArgumentException"/>.</summary>
    internal DepersonBeallitasok Beallitasok() =>
        new(
            Uri.TryCreate(BaseUrl, UriKind.Absolute, out var cim) ? cim : throw new ArgumentException("A Deperson címe nem abszolút cím.", nameof(BaseUrl)),
            TimeSpan.FromSeconds(IdokorlatMp));
}

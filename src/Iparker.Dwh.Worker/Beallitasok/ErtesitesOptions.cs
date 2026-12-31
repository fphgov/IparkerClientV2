using System.ComponentModel.DataAnnotations;
using System.Globalization;
using Iparker.Dwh.Infrastructure.Ertesites;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>Az értesítések beállításai (SPEC 7.4, 10: <c>Ertesites:*</c>); a szabályok az <see cref="ErtesitesBeallitasok"/>-ban.</summary>
public sealed class ErtesitesOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Ertesites";

    /// <summary>A relay.</summary>
    [ValidateObjectMembers]
    public ErtesitesSmtpOptions Smtp { get; set; } = new();

    /// <summary>A címzettek csoportonként.</summary>
    public ErtesitesCimzettekOptions Cimzettek { get; set; } = new();

    /// <summary>A token lejárata előtti figyelmeztetések napjai, <c>,</c>-vel elválasztva (FR-43).</summary>
    [Required]
    public string TokenFigyelmeztetesNap { get; set; } = "30,14,7";

    internal static ValidateOptionsResult Kiegeszito(ErtesitesOptions o) =>
        BeallitasEllenorzes.Ellenoriz("Ertesites", () => (o.Beallitasok(), o.FigyelmeztetesiNapok()));

    /// <summary>A figyelmeztetési napok számként, csökkenő sorrendben; érvénytelen értéknél <see cref="ArgumentException"/>.</summary>
    internal IReadOnlyList<int> FigyelmeztetesiNapok()
    {
        var napok = TokenFigyelmeztetesNap.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(n => int.TryParse(n, NumberStyles.None, CultureInfo.InvariantCulture, out var nap) && nap > 0
                ? nap
                : throw new ArgumentException("A TokenFigyelmeztetesNap pozitív egész számok vesszővel elválasztott listája.", nameof(TokenFigyelmeztetesNap)))
            .Distinct()
            .OrderDescending()
            .ToList();
        return napok.Count > 0 ? napok : throw new ArgumentException("A TokenFigyelmeztetesNap nem lehet üres.", nameof(TokenFigyelmeztetesNap));
    }

    /// <summary>Az Infrastructure beállításai; érvénytelen értéknél <see cref="ArgumentException"/>.</summary>
    internal ErtesitesBeallitasok Beallitasok() =>
        new(
            Smtp.Host,
            Smtp.Port,
            Smtp.Felado,
            ErtesitesBeallitasok.Cimlista(Cimzettek.Uzemelteto),
            ErtesitesBeallitasok.Cimlista(Cimzettek.Szakrendszergazda));
}

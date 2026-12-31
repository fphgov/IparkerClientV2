using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>
/// Az ütemezés beállításai (SPEC 10: <c>Utemezes:*</c>, D-12). A cron kifejezések ellenőrzése a Cronosszal a T-3.4-ben.
/// </summary>
public sealed class UtemezesOptions
{
    /// <summary>A konfigurációs szekció.</summary>
    public const string Szekcio = "Utemezes";

    /// <summary>A napi küldés cron kifejezése (FR-01).</summary>
    [Required]
    public string NapiKuldes { get; set; } = "30 1 * * *";

    /// <summary>Az esti státuszlekérdezés cron kifejezése (FR-03).</summary>
    [Required]
    public string StatuszLekerdezes { get; set; } = "0 20 * * *";

    /// <summary>Az üzleti nap időzónája (NFR-20).</summary>
    [Required]
    public string Idozona { get; set; } = "Europe/Budapest";

    internal static ValidateOptionsResult Kiegeszito(UtemezesOptions o)
    {
        try
        {
            _ = o.Zona();
            return ValidateOptionsResult.Success;
        }
        catch (TimeZoneNotFoundException)
        {
            return ValidateOptionsResult.Fail("Utemezes:Idozona: ismeretlen időzóna.");
        }
        catch (InvalidTimeZoneException)
        {
            return ValidateOptionsResult.Fail("Utemezes:Idozona: érvénytelen időzóna.");
        }
    }

    /// <summary>Az időzóna; ismeretlen azonosítónál <see cref="TimeZoneNotFoundException"/>.</summary>
    internal TimeZoneInfo Zona() => TimeZoneInfo.FindSystemTimeZoneById(Idozona);
}

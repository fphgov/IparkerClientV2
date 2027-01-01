using System.ComponentModel.DataAnnotations;
using Iparker.Dwh.Core.Utemezes;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Beallitasok;

/// <summary>
/// Az ütemezés beállításai (SPEC 10: <c>Utemezes:*</c>, D-12). A cron kifejezéseket a Cronos ellenőrzi (<see cref="Utemterv"/>).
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
        var hibak = new List<string>();
        if (!Utemterv.Ervenyes(o.NapiKuldes))
        {
            hibak.Add("Utemezes:NapiKuldes: hibás cron kifejezés (öt mező: perc óra nap hónap hét napja).");
        }

        if (!Utemterv.Ervenyes(o.StatuszLekerdezes))
        {
            hibak.Add("Utemezes:StatuszLekerdezes: hibás cron kifejezés (öt mező: perc óra nap hónap hét napja).");
        }

        try
        {
            _ = o.Zona();
        }
        catch (TimeZoneNotFoundException)
        {
            hibak.Add("Utemezes:Idozona: ismeretlen időzóna.");
        }
        catch (InvalidTimeZoneException)
        {
            hibak.Add("Utemezes:Idozona: érvénytelen időzóna.");
        }

        return hibak.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(hibak);
    }

    /// <summary>Az időzóna; ismeretlen azonosítónál <see cref="TimeZoneNotFoundException"/>.</summary>
    internal TimeZoneInfo Zona() => TimeZoneInfo.FindSystemTimeZoneById(Idozona);
}

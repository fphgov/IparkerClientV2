using Iparker.Dwh.Worker.Indulas;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker;

/// <summary>A host közös állandói és az indulási hiba naplózása (SPEC 9.4, 10).</summary>
internal static partial class WorkerHost
{
    /// <summary>A Windows-szolgáltatás neve (13.2).</summary>
    public const string SzolgaltatasNev = "IparkerDwh";

    /// <summary>A kilépési kód hibás konfigurációnál (a szolgáltatáskezelő és a Docker sikertelen indulásnak látja).</summary>
    public const int KonfiguracioHibaKilepesiKod = 2;

    /// <summary>A kilépési kód sikertelen indulási ellenőrzésnél (SPEC 9.4/5).</summary>
    public const int IndulasiHibaKilepesiKod = 3;

    /// <summary>A health végpont útvonala (SPEC 9.4/7).</summary>
    public const string HealthUtvonal = "/health";

    /// <summary>A worker HTTP-végpontjai: csak a <c>/health</c> (9.4/7, 0.23).</summary>
    public static void Vegpontok(IEndpointRouteBuilder app) => app.MapHealthChecks(HealthUtvonal);

    /// <summary>
    /// A kivételben lévő konfigurációs hibák: egy szekció hibájánál <see cref="OptionsValidationException"/>, többnél a
    /// host <see cref="AggregateException"/>-be csomagolja őket. Ha a kivétel nem (csak) konfigurációs hiba, üres lista.
    /// </summary>
    public static IReadOnlyList<OptionsValidationException> KonfiguracioHibak(Exception ex) => ex switch
    {
        OptionsValidationException o => [o],
        AggregateException a when a.InnerExceptions.All(i => i is OptionsValidationException) =>
            [.. a.InnerExceptions.Cast<OptionsValidationException>()],
        _ => [],
    };

    /// <summary>
    /// A hibás konfiguráció naplója: a hibás kulcsok és szabályok, értékek nélkül. A forrásgenerált és a kiegészítő
    /// ellenőrzések üzenetei csak a kulcs nevét tartalmazzák, titkot nem (NFR-10, NFR-30).
    /// </summary>
    public static void KonfiguracioHiba(ILogger logger, OptionsValidationException ex) =>
        KonfiguracioHibaNaplo(logger, ex.OptionsType.Name, ex.Failures);

    /// <summary>A sikertelen indulási ellenőrzés naplója; a kiváltó kivétel (pl. adatbázis-hiba) is bekerül.</summary>
    public static void IndulasiHiba(ILogger logger, IndulasiHibaException ex) =>
        IndulasiHibaNaplo(logger, ex.InnerException, ex.Ellenorzes, ex.Message);

    [LoggerMessage(
        EventId = IndulasEsemenyek.EllenorzesHiba,
        Level = LogLevel.Critical,
        Message = "A worker nem indul: sikertelen indulási ellenőrzés ({Ellenorzes}): {Ok}")]
    private static partial void IndulasiHibaNaplo(ILogger logger, Exception? ex, string ellenorzes, string ok);

    [LoggerMessage(
        EventId = IndulasEsemenyek.KonfiguracioHiba,
        Level = LogLevel.Critical,
        Message = "A worker nem indul: hibás konfiguráció ({Beallitas}): {Hibak}. Javítsd a beállítást (SPEC 10), és indítsd újra.")]
    private static partial void KonfiguracioHibaNaplo(ILogger logger, string beallitas, IEnumerable<string> hibak);
}

using DbUp;
using DbUp.Engine;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Infrastructure.Migracio;

/// <summary>
/// A küldési táblák sémájának migrálása (D-13, SPEC 8.3): a <c>db/migrations</c> scriptjei az assemblybe ágyazva,
/// névsorrendben, scriptenként saját tranzakcióban; a lefutottakat a <see cref="NaploTabla"/> tartja nyilván. Élesben
/// a worker nem migrál magától: a migrálás kézi parancs (T-3.13), induláskor csak a <see cref="HianyzoScriptekAsync"/>
/// ellenőrzés fut (T-3.3).
/// </summary>
public sealed partial class SemaMigralo
{
    /// <summary>A migrációs napló táblája (a webapp EF-naplójától független).</summary>
    public const string NaploTabla = "DwhMigracioNaplo";

    private const string Sema = "dbo";
    private const string ScriptElotag = "Iparker.Dwh.Migracio.";

    private readonly string _kapcsolatiKarakterlanc;
    private readonly ILogger<SemaMigralo> _logger;

    /// <summary>Létrehozza a migrálót.</summary>
    /// <param name="kapcsolatiKarakterlanc">Az IPARKER adatbázis (titok: nem kerülhet naplóba, NFR-10).</param>
    /// <param name="logger">Napló.</param>
    public SemaMigralo(string kapcsolatiKarakterlanc, ILogger<SemaMigralo> logger)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kapcsolatiKarakterlanc);
        ArgumentNullException.ThrowIfNull(logger);
        _kapcsolatiKarakterlanc = kapcsolatiKarakterlanc;
        _logger = logger;
    }

    /// <summary>A beágyazott scriptek neve sorrendben (kiterjesztéssel, előtag nélkül, pl. <c>0001_KuldesFeladat.sql</c>).</summary>
    public static IReadOnlyList<string> Scriptek { get; } =
    [
        .. typeof(SemaMigralo).Assembly.GetManifestResourceNames()
            .Where(Sajat)
            .Select(Nev)
            .Order(StringComparer.Ordinal),
    ];

    /// <summary>A várt sémaverzió: az utolsó beágyazott script neve.</summary>
    public static string VartVerzio => Scriptek[^1];

    /// <summary>
    /// Lefuttatja a még nem futott scripteket, és visszaadja a nevüket. A DbUp szinkron, ezért háttérszálon fut; a
    /// megszakítás csak a futás előtt hat, egy elkezdett script a tranzakciójával együtt végigfut.
    /// </summary>
    /// <exception cref="SemaMigracioException">Egy script hibával állt le; az addigiak érvényesek maradnak.</exception>
    public Task<IReadOnlyList<string>> MigralAsync(CancellationToken cancellationToken) =>
        Task.Run<IReadOnlyList<string>>(
            () =>
            {
                var eredmeny = Motor().PerformUpgrade();
                var lefutott = eredmeny.Scripts.Select(s => Nev(s.Name)).ToList();
                if (!eredmeny.Successful)
                {
                    var hibas = eredmeny.ErrorScript is null ? null : Nev(eredmeny.ErrorScript.Name);
                    MigracioHibaNaplo(eredmeny.Error, hibas ?? "?");
                    throw SemaMigracioException.Scriptnel(hibas, eredmeny.Error);
                }

                MigracioKeszNaplo(lefutott.Count, VartVerzio);
                return lefutott;
            },
            cancellationToken);

    /// <summary>A beágyazott, de az adatbázisban még nem futott scriptek (üres lista: a séma a várt verzión van).</summary>
    public Task<IReadOnlyList<string>> HianyzoScriptekAsync(CancellationToken cancellationToken) =>
        Task.Run<IReadOnlyList<string>>(
            () => [.. Motor().GetScriptsToExecute().Select(s => Nev(s.Name))],
            cancellationToken);

    private static bool Sajat(string eroforras) =>
        eroforras.StartsWith(ScriptElotag, StringComparison.Ordinal) && eroforras.EndsWith(".sql", StringComparison.Ordinal);

    private static string Nev(string eroforras) =>
        eroforras.StartsWith(ScriptElotag, StringComparison.Ordinal) ? eroforras[ScriptElotag.Length..] : eroforras;

    private UpgradeEngine Motor() =>
        DeployChanges.To
            .SqlDatabase(_kapcsolatiKarakterlanc)
            .WithScriptsEmbeddedInAssembly(typeof(SemaMigralo).Assembly, Sajat)
            .JournalToSqlTable(Sema, NaploTabla)
            .WithTransactionPerScript()
            .WithVariablesDisabled()
            .LogTo(_logger)
            .Build();

    [LoggerMessage(EventId = 3101, Level = LogLevel.Information, Message = "Sémamigráció kész: {ScriptDarab} script futott, a séma verziója {Verzio}.")]
    private partial void MigracioKeszNaplo(int scriptDarab, string verzio);

    [LoggerMessage(EventId = 3102, Level = LogLevel.Error, Message = "A sémamigráció a(z) {Script} scriptnél hibával leállt; az addigi scriptek érvényesek.")]
    private partial void MigracioHibaNaplo(Exception? ex, string script);
}

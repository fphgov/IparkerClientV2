using System.Data.Common;
using Iparker.Dwh.Infrastructure.Migracio;

namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// A sémaverzió ellenőrzése induláskor (D-13, SPEC 8.3): ha a beágyazott migrációs scriptek közül valamelyik még nem
/// futott le, a worker nem indul. A worker magától nem migrál; a migrálás a kézi <c>migrate</c> parancs (9.4/6).
/// </summary>
internal sealed partial class SemaVerzioLepes(SemaMigralo migralo, ILogger<SemaVerzioLepes> logger) : IIndulasiLepes
{
    private const string Nev = "Sémaverzió";

    public async Task VegrehajtAsync(CancellationToken cancellationToken)
    {
        IReadOnlyList<string> hianyzo;
        try
        {
            hianyzo = await migralo.HianyzoScriptekAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (DbException ex)
        {
            throw new IndulasiHibaException(
                Nev,
                "Az adatbázis nem érhető el, a sémaverzió nem ellenőrizhető (ConnectionStrings:Iparker, hálózat, jogosultság).",
                ex);
        }

        if (hianyzo.Count > 0)
        {
            var ok = $"Az adatbázis sémája nem a várt verzión van ({SemaMigralo.VartVerzio}); hiányzó scriptek: {string.Join(", ", hianyzo)}. "
                + "Futtasd a migrálást (migrate parancs, D-13), majd indítsd újra a workert.";
            throw new IndulasiHibaException(Nev, ok, null);
        }

        RendbenNaplo(SemaMigralo.VartVerzio);
    }

    [LoggerMessage(EventId = IndulasEsemenyek.SemaRendben, Level = LogLevel.Information, Message = "Az adatbázis sémája a várt verzión van ({Verzio}).")]
    private partial void RendbenNaplo(string verzio);
}

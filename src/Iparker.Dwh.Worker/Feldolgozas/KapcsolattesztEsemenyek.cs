using Iparker.Dwh.Core.Kapcsolatteszt;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>A kapcsolatteszt (FR-16) naplóeseményei, stabil azonosítóval (NFR-30); lépésenként egy esemény.</summary>
public static partial class KapcsolattesztEsemenyek
{
    /// <summary>A lépés rendben (<c>Information</c>).</summary>
    public const int LepesRendben = 1801;

    /// <summary>A lépés sikertelen (<c>Warning</c>: kézi teszt, az eredmény a Rendszer oldalon látszik).</summary>
    public const int LepesHiba = 1802;

    /// <summary>Az eredmény nem került a <c>WorkerAllapot</c>-ba, mert a példánynak nincs sora (<c>Warning</c>).</summary>
    public const int NincsMentve = 1803;

    /// <summary>Naplózza egy lépés eredményét.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="lepes">A lépés eredménye.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, LepesEredmeny lepes)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(lepes);
        if (lepes.Rendben)
        {
            LepesRendbenNaplo(logger, kuldesFeladatId, lepes.Nev, lepes.IdotartamMs, lepes.Uzenet);
        }
        else
        {
            LepesHibaNaplo(logger, kuldesFeladatId, lepes.Nev, lepes.IdotartamMs, lepes.Uzenet);
        }
    }

    /// <summary>Naplózza, hogy az eredmény nem került a <c>WorkerAllapot</c>-ba.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="peldany">A példány neve.</param>
    public static void NincsMentveNaploz(ILogger logger, int kuldesFeladatId, string peldany) =>
        NincsMentveNaplo(logger, kuldesFeladatId, peldany);

    [LoggerMessage(EventId = LepesRendben, Level = LogLevel.Information, Message = "Kapcsolatteszt (FR-16), KuldesFeladatId {KuldesFeladatId}: {Lepes} rendben ({IdotartamMs} ms). {Uzenet}")]
    private static partial void LepesRendbenNaplo(ILogger logger, int kuldesFeladatId, KapcsolattesztLepes lepes, long idotartamMs, string uzenet);

    [LoggerMessage(EventId = LepesHiba, Level = LogLevel.Warning, Message = "Kapcsolatteszt (FR-16), KuldesFeladatId {KuldesFeladatId}: {Lepes} sikertelen ({IdotartamMs} ms). {Uzenet}")]
    private static partial void LepesHibaNaplo(ILogger logger, int kuldesFeladatId, KapcsolattesztLepes lepes, long idotartamMs, string uzenet);

    [LoggerMessage(EventId = NincsMentve, Level = LogLevel.Warning, Message = "A kapcsolatteszt eredménye nem került a WorkerAllapot-ba, mert a(z) {Peldany} példánynak még nincs sora (KuldesFeladatId {KuldesFeladatId}).")]
    private static partial void NincsMentveNaplo(ILogger logger, int kuldesFeladatId, string peldany);
}

using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A megszakadt küldés kézi lezárásának (FR-15) naplóeseményei, stabil azonosítóval (NFR-30). Az indoklás nem kerül a
/// naplóba (a <c>KuldesFeladat</c>-ban és a <c>KuldesLogEsemeny</c>-ben van).
/// </summary>
public static partial class KuldesLezarasEsemenyek
{
    /// <summary>A küldés kézzel lezárva, 901 → 902 (<c>Information</c>).</summary>
    public const int Lezarva = 1701;

    /// <summary>A küldés nem zárható le, vagy nincs meg (<c>Warning</c>).</summary>
    public const int NemZarhatoLe = 1702;

    /// <summary>Naplózza a lezárás eredményét.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="e">Az eredmény.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, KuldesLezarasEredmeny e)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(e);
        if (e.Kimenet == KuldesLezarasKimenet.Lezarva)
        {
            LezarvaNaplo(logger, kuldesFeladatId, e.KuldesLogId);
        }
        else
        {
            NemZarhatoLeNaplo(logger, kuldesFeladatId, e.KuldesLogId, e.Kimenet, e.Allapot);
        }
    }

    [LoggerMessage(EventId = Lezarva, Level = LogLevel.Information, Message = "A megszakadt küldés kézzel lezárva, 901 → 902 (FR-15): KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}.")]
    private static partial void LezarvaNaplo(ILogger logger, int kuldesFeladatId, int kuldesLogId);

    [LoggerMessage(EventId = NemZarhatoLe, Level = LogLevel.Warning, Message = "A küldés nem zárható le kézzel (FR-15): KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, {Kimenet}, állapot {Allapot}.")]
    private static partial void NemZarhatoLeNaplo(ILogger logger, int kuldesFeladatId, int kuldesLogId, KuldesLezarasKimenet kimenet, int? allapot);
}

using Iparker.Dwh.Core.Egyeztetes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// Az automatikus egyeztetés (FR-08, 6.9a) naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok az
/// üzemeltetési leírásban (T-7.5). A hibanapló tartalma nem kerül a naplóba.
/// </summary>
public static partial class EgyeztetesEsemenyek
{
    /// <summary>A lánc automatikusan javítva (BR-59; <c>Warning</c>: várt, de figyelendő üzleti kimenet).</summary>
    public const int Javitva = 1601;

    /// <summary>A 203 más okból jött, a kliens is így tudja (BR-59; <c>Warning</c>).</summary>
    public const int NincsTeendo = 1602;

    /// <summary>A lánc blokkolt, admin döntés kell (BR-59, BR-59b; <c>Error</c>, riasztási pont).</summary>
    public const int Blokkolt = 1603;

    /// <summary>A 203-as hibaüzenetből az intervallum nem olvasható ki (BR-58/3; <c>Warning</c>).</summary>
    public const int NincsIntervallum = 1604;

    /// <summary>Naplózza az egyeztetés eredményét a kimenet szerinti eseménnyel.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="e">Az eredmény.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, EgyeztetesEredmeny e)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(e);
        switch (e.Kimenet)
        {
            case EgyeztetesKimenet.Javitva:
                var javitas = (EgyeztetesDontes.Javitas)e.Dontes!;
                JavitvaNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, javitas.IgazoltKuldesLogId, javitas.KovetkezoTol, e.Uzenet);
                break;
            case EgyeztetesKimenet.NincsTeendo:
                NincsTeendoNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.Uzenet);
                break;
            case EgyeztetesKimenet.Blokkolt:
                BlokkoltNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.Ok, e.Uzenet);
                break;
            case EgyeztetesKimenet.NincsIntervallum:
                NincsIntervallumNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(e), e.Kimenet, "Ismeretlen kimenet.");
        }
    }

    [LoggerMessage(EventId = Javitva, Level = LogLevel.Warning, Message = "Automatikus egyeztetés: a lánc javítva: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}), igazolt küldés {IgazoltKuldesLogId}, folytatás {KovetkezoTol}. {Uzenet}")]
    private static partial void JavitvaNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, int igazoltKuldesLogId, DateOnly kovetkezoTol, string uzenet);

    [LoggerMessage(EventId = NincsTeendo, Level = LogLevel.Warning, Message = "Automatikus egyeztetés: nincs teendő: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}). {Uzenet}")]
    private static partial void NincsTeendoNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string uzenet);

    [LoggerMessage(EventId = Blokkolt, Level = LogLevel.Error, Message = "Automatikus egyeztetés: a lánc blokkolt, admin döntés kell: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}), ok: {Ok}. {Uzenet}")]
    private static partial void BlokkoltNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, BlokkolasOka? ok, string uzenet);

    [LoggerMessage(EventId = NincsIntervallum, Level = LogLevel.Warning, Message = "Automatikus egyeztetés: a 203-as hibaüzenetből az intervallum nem olvasható ki (BR-58/3): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}).")]
    private static partial void NincsIntervallumNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId);
}

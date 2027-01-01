using Iparker.Dwh.Core.Statusz;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A státuszlekérdezés (FR-03, FR-04, BR-51, BR-62) naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok
/// az üzemeltetési leírásban (T-7.5). Küldésenként egy esemény, a kötelező mezőkkel; a hibanapló tartalma nem kerül a
/// naplóba.
/// </summary>
public static partial class StatuszEsemenyek
{
    /// <summary>A DWH sikeresnek jelezte a küldést (50 vagy 6; <c>Information</c>).</summary>
    public const int Lezarult = 1501;

    /// <summary>A DWH hibát jelzett; a hibanapló letöltve vagy nincs (BR-60c) (<c>Error</c>, riasztási pont).</summary>
    public const int DwhHiba = 1502;

    /// <summary>A küldés továbbra is függő (3, 0) (<c>Information</c>).</summary>
    public const int Fuggo = 1503;

    /// <summary>A státuszlekérdezés az újrapróbálás után sem sikerült (BR-62; <c>Warning</c>).</summary>
    public const int NemSikerult = 1504;

    /// <summary>A függő küldésnek nincs DWH <c>documentId</c>-ja (<c>Error</c>, riasztási pont).</summary>
    public const int NincsDokumentumAzonosito = 1505;

    /// <summary>A hibanapló letöltése sikertelen (FR-04; <c>Warning</c>).</summary>
    public const int HibanaploSikertelen = 1506;

    /// <summary>Az esti lekérdezés után is függő küldés (FR-46; <c>Warning</c>, az e-mail a T-3.15-ben).</summary>
    public const int EsteIsFuggo = 1507;

    /// <summary>Naplózza egy küldés státuszlekérdezésének eredményét a kimenet szerinti eseménnyel.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="e">Az eredmény.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, StatuszLekerdezesEredmeny e)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(e);
        switch (e.Kimenet)
        {
            case StatuszLekerdezesKimenet.Lezarult:
                LezarultNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.DocumentId, e.RegiStatusz, e.UjStatusz);
                break;
            case StatuszLekerdezesKimenet.DwhHiba:
                DwhHibaNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.DocumentId, e.RegiStatusz, e.UjStatusz, e.Hibanaplo, e.Uzenet);
                break;
            case StatuszLekerdezesKimenet.Fuggo:
                FuggoNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.DocumentId, e.UjStatusz);
                break;
            case StatuszLekerdezesKimenet.NemSikerult:
                NemSikerultNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.DocumentId, e.Uzenet);
                break;
            case StatuszLekerdezesKimenet.NincsDokumentumAzonosito:
                NincsDokumentumAzonositoNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.UjStatusz);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(e), e.Kimenet, "Ismeretlen kimenet.");
        }

        if (e.Hibanaplo == HibanaploKimenet.NemSikerult)
        {
            HibanaploSikertelenNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.DocumentId);
        }

        // FR-08: az automatikus egyeztetés saját eseménnyel (16xx).
        if (e.Egyeztetes is { } egyeztetes)
        {
            EgyeztetesEsemenyek.Naploz(logger, kuldesFeladatId, egyeztetes);
        }
    }

    /// <summary>Az esti lekérdezés után is függő küldések (FR-46): küldésenként egy <c>Warning</c>.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="eredmenyek">Az esti lekérdezés eredményei.</param>
    public static void EsteIsFuggoNaploz(ILogger logger, int kuldesFeladatId, IEnumerable<StatuszLekerdezesEredmeny> eredmenyek)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(eredmenyek);
        foreach (var e in eredmenyek.Where(e => StatuszLekerdezes.FuggoE(e.UjStatusz)))
        {
            EsteIsFuggoNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.DocumentId, e.UjStatusz);
        }
    }

    [LoggerMessage(EventId = Lezarult, Level = LogLevel.Information, Message = "A DWH sikeresnek jelezte a küldést: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, DocumentId {DocumentId}), {RegiStatusz} → {UjStatusz}.")]
    private static partial void LezarultNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string? documentId, int regiStatusz, int ujStatusz);

    [LoggerMessage(EventId = DwhHiba, Level = LogLevel.Error, Message = "A DWH hibát jelzett: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, DocumentId {DocumentId}), {RegiStatusz} → {UjStatusz}, hibanapló: {Hibanaplo}. {Uzenet}")]
    private static partial void DwhHibaNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string? documentId, int regiStatusz, int ujStatusz, HibanaploKimenet hibanaplo, string uzenet);

    [LoggerMessage(EventId = Fuggo, Level = LogLevel.Information, Message = "A küldés még függő: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, DocumentId {DocumentId}), állapot {Statusz}.")]
    private static partial void FuggoNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string? documentId, int statusz);

    [LoggerMessage(EventId = NemSikerult, Level = LogLevel.Warning, Message = "A státuszlekérdezés sikertelen (BR-62): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, DocumentId {DocumentId}): {Ok}")]
    private static partial void NemSikerultNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string? documentId, string ok);

    [LoggerMessage(EventId = NincsDokumentumAzonosito, Level = LogLevel.Error, Message = "A függő küldésnek nincs DWH documentId-ja, a státusz nem kérdezhető le: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}), állapot {Statusz}.")]
    private static partial void NincsDokumentumAzonositoNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, int statusz);

    [LoggerMessage(EventId = HibanaploSikertelen, Level = LogLevel.Warning, Message = "A DWH hibanapló letöltése sikertelen (FR-04): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, DocumentId {DocumentId}).")]
    private static partial void HibanaploSikertelenNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string? documentId);

    [LoggerMessage(EventId = EsteIsFuggo, Level = LogLevel.Warning, Message = "A küldés az esti státuszlekérdezéskor is függő (FR-46): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, DocumentId {DocumentId}), állapot {Statusz}.")]
    private static partial void EsteIsFuggoNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int kuldesLogId, string? documentId, int statusz);
}

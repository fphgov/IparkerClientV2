using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A dry-run (FR-12) naplóeseményeinek stabil azonosítói (NFR-30). A dry-run diagnosztikai eszköz, küldés nem indul,
/// ezért egyik esemény sem riasztási pont.
/// </summary>
public static partial class DryRunEsemenyek
{
    /// <summary>A dry-run csomag elkészült (<c>Information</c>).</summary>
    public const int Kesz = 1310;

    /// <summary>A dry-run csomag üres (BR-21; <c>Information</c>).</summary>
    public const int Ures = 1311;

    /// <summary>A dry-run előellenőrzése hibát talált (FR-07; <c>Warning</c>).</summary>
    public const int EloellenorzesHiba = 1312;

    /// <summary>A dry-run csomag előkészítése hibával leállt (<c>Warning</c>).</summary>
    public const int Sikertelen = 1313;

    /// <summary>Naplózza a dry-run eredményét a kimenet szerinti eseménnyel.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="e">Az eredmény.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, DryRunEredmeny e)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(e);
        switch (e.Kimenet)
        {
            case DryRunKimenet.Kesz:
                KeszNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.Csomagnev, e.Meret);
                break;
            case DryRunKimenet.Ures:
                UresNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.Csomagnev);
                break;
            case DryRunKimenet.EloellenorzesHiba:
                EloellenorzesHibaNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.Csomagnev, e.Uzenet);
                break;
            case DryRunKimenet.Sikertelen:
                SikertelenNaplo(logger, e.Kivetel, e.AdatkorKod, kuldesFeladatId, e.Csomagnev, e.Uzenet);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(e), e.Kimenet, "Ismeretlen kimenet.");
        }
    }

    [LoggerMessage(EventId = Kesz, Level = LogLevel.Information, Message = "Dry-run csomag elkészült: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, {Csomagnev}, {Meret} bájt).")]
    private static partial void KeszNaplo(ILogger logger, string adatkor, int kuldesFeladatId, string csomagnev, int? meret);

    [LoggerMessage(EventId = Ures, Level = LogLevel.Information, Message = "Dry-run: üres csomag: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, {Csomagnev}).")]
    private static partial void UresNaplo(ILogger logger, string adatkor, int kuldesFeladatId, string csomagnev);

    [LoggerMessage(EventId = EloellenorzesHiba, Level = LogLevel.Warning, Message = "Dry-run: az előellenőrzés hibát talált: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, {Csomagnev}): {Ok}")]
    private static partial void EloellenorzesHibaNaplo(ILogger logger, string adatkor, int kuldesFeladatId, string csomagnev, string ok);

    [LoggerMessage(EventId = Sikertelen, Level = LogLevel.Warning, Message = "Dry-run: a csomag előkészítése sikertelen: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, {Csomagnev}): {Ok}")]
    private static partial void SikertelenNaplo(ILogger logger, Exception? kivetel, string adatkor, int kuldesFeladatId, string csomagnev, string ok);
}

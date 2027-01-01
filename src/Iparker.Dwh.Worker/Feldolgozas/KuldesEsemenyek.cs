using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A küldési folyamat (SPEC 9.4/3) naplóeseményeinek stabil azonosítói (NFR-30); a riasztási pontok az üzemeltetési
/// leírásban (T-7.5). Adatkörönként egy esemény, a kötelező mezőkkel.
/// </summary>
public static partial class KuldesEsemenyek
{
    /// <summary>A DWH átvette a csomagot (3; <c>Information</c>).</summary>
    public const int Feltoltve = 1301;

    /// <summary>A lánc naprakész, nincs teendő (BR-10; <c>Information</c>).</summary>
    public const int Naprakesz = 1302;

    /// <summary>Függő küldés miatt kihagyva (BR-51; <c>Information</c>).</summary>
    public const int FuggoMiattKihagyva = 1303;

    /// <summary>A küldés nem indítható, beavatkozás vagy egyeztetés kell (BR-13, BR-55, BR-57; <c>Error</c>, riasztási pont).</summary>
    public const int Blokkolt = 1304;

    /// <summary>A küldés 60-as állapotba került (<c>Error</c>, riasztási pont).</summary>
    public const int Sikertelen = 1305;

    /// <summary>A feltöltés kimenetele bizonytalan, 903 (BR-57; <c>Warning</c>, az egyeztetés automatikus, T-3.9).</summary>
    public const int Bizonytalan = 1306;

    /// <summary>A feltöltés váratlan hibával megszakadt, 901 (BR-55; <c>Error</c>, riasztási pont).</summary>
    public const int Megszakadt = 1307;

    /// <summary>
    /// „A csomag már létezik.” válasz nélküli kísérlet után, 901 (BR-60b; <c>Error</c>, riasztási pont: admin döntés).
    /// </summary>
    public const int MarLetezik = 1308;

    /// <summary>„A csomag már létezik.” az első válaszra, 60: a BR-14 sérült (BR-60b; <c>Error</c>, riasztási pont).</summary>
    public const int CsomagnevUtkozes = 1309;

    /// <summary>Naplózza az adatkör küldésének eredményét a kimenet szerinti eseménnyel.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="e">Az eredmény.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, AdatkorKuldesEredmeny e)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(e);
        switch (e.Kimenet)
        {
            case AdatkorKuldesKimenet.Feltoltve:
                FeltoltveNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.FeladasAzonosito, e.DocumentId, e.Csomagnev, e.Ures);
                break;
            case AdatkorKuldesKimenet.Naprakesz:
                NaprakeszNaplo(logger, e.AdatkorKod, kuldesFeladatId);
                break;
            case AdatkorKuldesKimenet.FuggoMiattKihagyva:
                FuggoNaplo(logger, e.AdatkorKod, kuldesFeladatId);
                break;
            case AdatkorKuldesKimenet.Blokkolt:
                BlokkoltNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.Okok is null ? string.Empty : string.Join(", ", e.Okok));
                break;
            case AdatkorKuldesKimenet.Sikertelen:
                SikertelenNaplo(logger, e.Kivetel, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.FeladasAzonosito, e.Uzenet);
                break;
            case AdatkorKuldesKimenet.Bizonytalan:
                BizonytalanNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.FeladasAzonosito, e.Uzenet);
                break;
            case AdatkorKuldesKimenet.Megszakadt:
                MegszakadtNaplo(logger, e.Kivetel, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.FeladasAzonosito);
                break;
            case AdatkorKuldesKimenet.MarLetezik:
                MarLetezikNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.FeladasAzonosito, e.Csomagnev, e.Uzenet);
                break;
            case AdatkorKuldesKimenet.CsomagnevUtkozes:
                CsomagnevUtkozesNaplo(logger, e.AdatkorKod, kuldesFeladatId, e.KuldesLogId, e.FeladasAzonosito, e.Csomagnev, e.Uzenet);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(e), e.Kimenet, "Ismeretlen kimenet.");
        }
    }

    [LoggerMessage(EventId = Feltoltve, Level = LogLevel.Information, Message = "Csomag feltöltve: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, FeladasAzonosito {FeladasAzonosito}, DocumentId {DocumentId}, {Csomagnev}, üres: {Ures}).")]
    private static partial void FeltoltveNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? kuldesLogId, Guid? feladasAzonosito, string? documentId, string? csomagnev, bool ures);

    [LoggerMessage(EventId = Naprakesz, Level = LogLevel.Information, Message = "A lánc naprakész, nincs teendő: {Adatkor} (KuldesFeladatId {KuldesFeladatId}).")]
    private static partial void NaprakeszNaplo(ILogger logger, string adatkor, int kuldesFeladatId);

    [LoggerMessage(EventId = FuggoMiattKihagyva, Level = LogLevel.Information, Message = "Függő küldés miatt kihagyva (BR-51): {Adatkor} (KuldesFeladatId {KuldesFeladatId}).")]
    private static partial void FuggoNaplo(ILogger logger, string adatkor, int kuldesFeladatId);

    [LoggerMessage(EventId = Blokkolt, Level = LogLevel.Error, Message = "A küldés nem indítható, beavatkozás kell: {Adatkor} (KuldesFeladatId {KuldesFeladatId}), okok: {Okok}.")]
    private static partial void BlokkoltNaplo(ILogger logger, string adatkor, int kuldesFeladatId, string okok);

    [LoggerMessage(EventId = Sikertelen, Level = LogLevel.Error, Message = "A küldés sikertelen (60): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, FeladasAzonosito {FeladasAzonosito}): {Ok}")]
    private static partial void SikertelenNaplo(ILogger logger, Exception? kivetel, string adatkor, int kuldesFeladatId, int? kuldesLogId, Guid? feladasAzonosito, string ok);

    [LoggerMessage(EventId = Bizonytalan, Level = LogLevel.Warning, Message = "A feltöltés kimenetele bizonytalan (903, BR-57): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, FeladasAzonosito {FeladasAzonosito}): {Ok}")]
    private static partial void BizonytalanNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? kuldesLogId, Guid? feladasAzonosito, string ok);

    [LoggerMessage(EventId = Megszakadt, Level = LogLevel.Error, Message = "A feltöltés váratlan hibával megszakadt (901, BR-55): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, FeladasAzonosito {FeladasAzonosito}).")]
    private static partial void MegszakadtNaplo(ILogger logger, Exception? kivetel, string adatkor, int kuldesFeladatId, int? kuldesLogId, Guid? feladasAzonosito);

    [LoggerMessage(EventId = MarLetezik, Level = LogLevel.Error, Message = "A csomag már létezik, az állapota nem kérdezhető; admin döntés kell (901, BR-60b): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, FeladasAzonosito {FeladasAzonosito}, {Csomagnev}): {Ok}")]
    private static partial void MarLetezikNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? kuldesLogId, Guid? feladasAzonosito, string? csomagnev, string ok);

    [LoggerMessage(EventId = CsomagnevUtkozes, Level = LogLevel.Error, Message = "Csomagnév-ütközés, a BR-14 sérült (60, BR-60b): {Adatkor} (KuldesFeladatId {KuldesFeladatId}, KuldesLogId {KuldesLogId}, FeladasAzonosito {FeladasAzonosito}, {Csomagnev}): {Ok}")]
    private static partial void CsomagnevUtkozesNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? kuldesLogId, Guid? feladasAzonosito, string? csomagnev, string ok);
}

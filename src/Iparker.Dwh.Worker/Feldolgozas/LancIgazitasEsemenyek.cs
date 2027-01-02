using Iparker.Dwh.Core.Egyeztetes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A kézi lánc-igazítás (FR-21, BR-59d) naplóeseményeinek stabil azonosítói (NFR-30). Admin által indított, felületen
/// követett művelet; a kimenet a feladat eredményében is látszik, ezért egyik sem riasztási pont.
/// </summary>
public static partial class LancIgazitasEsemenyek
{
    /// <summary>Az előnézet elkészült, a lánc javítható (<c>Information</c>).</summary>
    public const int Elonezet = 1901;

    /// <summary>Az előnézet szerint a lánc így nem igazítható (<c>Warning</c>).</summary>
    public const int NemJavithato = 1902;

    /// <summary>A lánc-igazítás végrehajtva (<c>Information</c>).</summary>
    public const int Vegrehajtva = 1903;

    /// <summary>A hivatkozott előnézet nem megfelelő (<c>Warning</c>).</summary>
    public const int ErvenytelenElonezet = 1904;

    /// <summary>A küldési napló az előnézet óta megváltozott, új előnézet kell (<c>Warning</c>).</summary>
    public const int ElavultElonezet = 1905;

    /// <summary>Naplózza az eredményt a kimenet szerinti eseménnyel.</summary>
    /// <param name="logger">A napló.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="e">Az eredmény.</param>
    public static void Naploz(ILogger logger, int kuldesFeladatId, LancIgazitasEredmeny e)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(e);
        var adatkor = e.AdatkorKod;
        switch (e.Kimenet)
        {
            case LancIgazitasKimenet.Elonezet:
                ElonezetNaplo(logger, adatkor, kuldesFeladatId, e.IgazoltKuldesLogId);
                break;
            case LancIgazitasKimenet.NemJavithato:
                NemJavithatoNaplo(logger, adatkor, kuldesFeladatId, e.Ok?.ToString() ?? "NincsTeendo");
                break;
            case LancIgazitasKimenet.Vegrehajtva:
                VegrehajtvaNaplo(logger, adatkor, kuldesFeladatId, e.ElonezetFeladatId, e.IgazoltKuldesLogId);
                break;
            case LancIgazitasKimenet.ErvenytelenElonezet:
                ErvenytelenNaplo(logger, adatkor, kuldesFeladatId, e.ElonezetFeladatId, e.Uzenet);
                break;
            case LancIgazitasKimenet.ElavultElonezet:
                ElavultNaplo(logger, adatkor, kuldesFeladatId, e.ElonezetFeladatId);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(e), e.Kimenet, "Ismeretlen kimenet.");
        }
    }

    [LoggerMessage(EventId = Elonezet, Level = LogLevel.Information, Message = "Lánc-igazítás előnézete elkészült: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, igazolandó KuldesLogId {KuldesLogId}).")]
    private static partial void ElonezetNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? kuldesLogId);

    [LoggerMessage(EventId = NemJavithato, Level = LogLevel.Warning, Message = "Lánc-igazítás előnézete: a lánc így nem igazítható: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, ok: {Ok}).")]
    private static partial void NemJavithatoNaplo(ILogger logger, string adatkor, int kuldesFeladatId, string ok);

    [LoggerMessage(EventId = Vegrehajtva, Level = LogLevel.Information, Message = "Lánc-igazítás végrehajtva: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, előnézet {ElonezetFeladatId}, igazolt KuldesLogId {KuldesLogId}).")]
    private static partial void VegrehajtvaNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? elonezetFeladatId, int? kuldesLogId);

    [LoggerMessage(EventId = ErvenytelenElonezet, Level = LogLevel.Warning, Message = "Lánc-igazítás: a hivatkozott előnézet nem megfelelő: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, előnézet {ElonezetFeladatId}): {Ok}")]
    private static partial void ErvenytelenNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? elonezetFeladatId, string ok);

    [LoggerMessage(EventId = ElavultElonezet, Level = LogLevel.Warning, Message = "Lánc-igazítás: a küldési napló az előnézet óta megváltozott, új előnézet kell: {Adatkor} (KuldesFeladatId {KuldesFeladatId}, előnézet {ElonezetFeladatId}).")]
    private static partial void ElavultNaplo(ILogger logger, string adatkor, int kuldesFeladatId, int? elonezetFeladatId);
}

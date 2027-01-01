using System.Data.Common;
using System.Reflection;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Worker.Beallitasok;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A feladatfeldolgozó háttérszolgáltatás (SPEC 9.4/2, 0.21; FR-19, FR-20, BR-70): <c>Feladat:LekerdezesiIdokozMp</c>
/// időközönként a <see cref="FeladatFeldolgozas"/> egy körét futtatja; ha talált feladatot, várakozás nélkül nézi a
/// következőt, így a sor egymás után lemegy. Csak összeköt és naplóz: a döntések a Core-ban vannak.
/// </summary>
internal sealed partial class FeladatFeldolgozo(
    FeladatFeldolgozas feldolgozas,
    IOptions<FeladatOptions> beallitasok,
    TimeProvider ido,
    ILogger<FeladatFeldolgozo> logger) : BackgroundService
{
    private bool _zarFoglalt;

    /// <summary>A <c>KuldesFeladat.WorkerPeldany</c> értéke: gépnév és verzió.</summary>
    internal static string Peldany { get; } =
        Environment.MachineName + " "
        + (typeof(FeladatFeldolgozo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?");

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var idokoz = TimeSpan.FromSeconds(beallitasok.Value.LekerdezesiIdokozMp);
        IndultNaplo(idokoz, Peldany);

        while (!stoppingToken.IsCancellationRequested)
        {
            if (!await KorAsync(stoppingToken).ConfigureAwait(false))
            {
                await Task.Delay(idokoz, ido, stoppingToken).ConfigureAwait(false);
            }
        }
    }

    // Igaz, ha feladatot dolgozott fel, és a következő kör azonnal jöhet.
    private async Task<bool> KorAsync(CancellationToken stoppingToken)
    {
        FeldolgozasEredmeny eredmeny;
        try
        {
            eredmeny = await feldolgozas.EgyetFeldolgozAsync(Peldany, stoppingToken).ConfigureAwait(false);
        }
        catch (Exception ex) when ((ex is DbException or TimeoutException or KuldesiZarHibaException) && !stoppingToken.IsCancellationRequested)
        {
            // Átmeneti hiba (BR-60): a feldolgozó nem áll le. Ha a lezárás maradt el, a feladat Fut marad (BR-55).
            KorSikertelenNaplo(ex);
            return false;
        }

        switch (eredmeny)
        {
            case FeldolgozasEredmeny.Semmi { Foglalt: true }:
                if (!_zarFoglalt)
                {
                    ZarFoglaltNaplo();
                }
                else
                {
                    ZarMegFoglaltNaplo();
                }

                _zarFoglalt = true;
                return false;

            case FeldolgozasEredmeny.Semmi:
                ZarSzabad();
                return false;

            case FeldolgozasEredmeny.Feldolgozva f:
                ZarSzabad();
                Naplo(f);
                return f.Kimenet != FeladatKimenet.Megszakitva;

            default:
                throw new InvalidOperationException("Ismeretlen feldolgozási eredmény.");
        }
    }

    private void ZarSzabad()
    {
        if (_zarFoglalt)
        {
            ZarFelszabadultNaplo();
            _zarFoglalt = false;
        }
    }

    private void Naplo(FeldolgozasEredmeny.Feldolgozva f)
    {
        var id = f.Feladat.Id;
        var tipus = f.Feladat.Tipus;
        var adatkor = f.Feladat.AdatkorId;
        switch (f.Kimenet)
        {
            case FeladatKimenet.Vegrehajtva when f.Lezaras.Sikeres:
                KeszNaplo(id, tipus, adatkor, f.Lezaras.KuldesLogId);
                break;
            case FeladatKimenet.Vegrehajtva:
                HibasNaplo(id, tipus, adatkor, f.Lezaras.KuldesLogId, f.Lezaras.Uzenet);
                break;
            case FeladatKimenet.Ervenytelen:
                ErvenytelenNaplo(id, tipus, adatkor, string.Join(", ", f.ElutasitasOkai));
                break;
            case FeladatKimenet.NincsVegrehajto:
                NincsVegrehajtoNaplo(id, tipus);
                break;
            case FeladatKimenet.Kivetel:
                KivetelNaplo(f.Kivetel, id, tipus, adatkor);
                break;
            case FeladatKimenet.Megszakitva:
                MegszakitvaNaplo(id, tipus, adatkor);
                break;
        }

        if (!f.Lezarva)
        {
            NemZarhatoLeNaplo(id, tipus, f.Lezaras.Allapot);
        }
    }

    [LoggerMessage(EventId = FeladatEsemenyek.Indult, Level = LogLevel.Information, Message = "A feladatfeldolgozó elindult ({WorkerPeldany}), lekérdezési időköz: {Idokoz}.")]
    private partial void IndultNaplo(TimeSpan idokoz, string workerPeldany);

    [LoggerMessage(EventId = FeladatEsemenyek.Kesz, Level = LogLevel.Information, Message = "A feladat lefutott: {FeladatTipus} (KuldesFeladatId {KuldesFeladatId}, Adatkor {Adatkor}, KuldesLogId {KuldesLogId}).")]
    private partial void KeszNaplo(int kuldesFeladatId, string feladatTipus, int? adatkor, int? kuldesLogId);

    [LoggerMessage(EventId = FeladatEsemenyek.Hibas, Level = LogLevel.Warning, Message = "A feladat hibával zárult: {FeladatTipus} (KuldesFeladatId {KuldesFeladatId}, Adatkor {Adatkor}, KuldesLogId {KuldesLogId}): {EredmenyUzenet}")]
    private partial void HibasNaplo(int kuldesFeladatId, string feladatTipus, int? adatkor, int? kuldesLogId, string eredmenyUzenet);

    [LoggerMessage(EventId = FeladatEsemenyek.Ervenytelen, Level = LogLevel.Warning, Message = "A feladat a végrehajtás előtti ellenőrzéskor érvénytelen (FR-19): {FeladatTipus} (KuldesFeladatId {KuldesFeladatId}, Adatkor {Adatkor}), okok: {Okok}.")]
    private partial void ErvenytelenNaplo(int kuldesFeladatId, string feladatTipus, int? adatkor, string okok);

    [LoggerMessage(EventId = FeladatEsemenyek.NincsVegrehajto, Level = LogLevel.Warning, Message = "A(z) {FeladatTipus} feladattípust ez a worker-verzió még nem hajtja végre (KuldesFeladatId {KuldesFeladatId}); a feladat Hibas.")]
    private partial void NincsVegrehajtoNaplo(int kuldesFeladatId, string feladatTipus);

    [LoggerMessage(EventId = FeladatEsemenyek.Kivetel, Level = LogLevel.Error, Message = "A feladat végrehajtása váratlan hibával állt le: {FeladatTipus} (KuldesFeladatId {KuldesFeladatId}, Adatkor {Adatkor}); a feladat Hibas.")]
    private partial void KivetelNaplo(Exception? ex, int kuldesFeladatId, string feladatTipus, int? adatkor);

    [LoggerMessage(EventId = FeladatEsemenyek.Megszakitva, Level = LogLevel.Warning, Message = "A worker leállítása megszakította a feladatot: {FeladatTipus} (KuldesFeladatId {KuldesFeladatId}, Adatkor {Adatkor}); a feladat Hibas.")]
    private partial void MegszakitvaNaplo(int kuldesFeladatId, string feladatTipus, int? adatkor);

    [LoggerMessage(EventId = FeladatEsemenyek.NemZarhatoLe, Level = LogLevel.Error, Message = "A feladat lezárása ({Allapot}) nem íródott ki, mert közben már nem futott (KuldesFeladatId {KuldesFeladatId}, {FeladatTipus}).")]
    private partial void NemZarhatoLeNaplo(int kuldesFeladatId, string feladatTipus, string allapot);

    [LoggerMessage(EventId = FeladatEsemenyek.ZarFoglalt, Level = LogLevel.Warning, Message = "A küldési zár foglalt (BR-70): másik küldési művelet fut; a feladatok várnak.")]
    private partial void ZarFoglaltNaplo();

    [LoggerMessage(EventId = FeladatEsemenyek.ZarFoglalt, Level = LogLevel.Debug, Message = "A küldési zár továbbra is foglalt (BR-70).")]
    private partial void ZarMegFoglaltNaplo();

    [LoggerMessage(EventId = FeladatEsemenyek.ZarFelszabadult, Level = LogLevel.Information, Message = "A küldési zár felszabadult; a feladatok feldolgozása folytatódik.")]
    private partial void ZarFelszabadultNaplo();

    [LoggerMessage(EventId = FeladatEsemenyek.KorSikertelen, Level = LogLevel.Warning, Message = "A feladatfeldolgozás köre adatbázis- vagy zárhiba miatt elmaradt; a következő körben újrapróbálja.")]
    private partial void KorSikertelenNaplo(Exception ex);
}

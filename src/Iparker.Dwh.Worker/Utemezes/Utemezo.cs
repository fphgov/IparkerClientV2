using System.Data.Common;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Utemezes;
using Iparker.Dwh.Worker.Beallitasok;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Utemezes;

/// <summary>
/// Az ütemező (SPEC 9.4/1, FR-01, FR-03, D-12): a cron szerinti időpontokban <see cref="FeladatTipus.NapiKuldes"/> és
/// <see cref="FeladatTipus.StatuszLekerdezes"/> feladatot szúr be; a végrehajtás a feladatfeldolgozó dolga (T-3.5).
/// Induláskor az aznap már elmúlt, de még be nem szúrt időpontot pótolja; korábbi napot nem, azt a BR-10 a következő
/// küldésben lefedi (0.19). A beszúrás üzleti naponként idempotens, így az újraindítás és az ismételt próba sem duplikál.
/// </summary>
internal sealed partial class Utemezo(
    IKuldesFeladatRepository repository,
    IOptions<UtemezesOptions> beallitasok,
    TimeProvider ido,
    ILogger<Utemezo> logger) : BackgroundService
{
    /// <summary>A leghosszabb várakozás két újraszámolás között: az óra átállítását legkésőbb ennyi idő után követi.</summary>
    internal static readonly TimeSpan MaxVarakozas = TimeSpan.FromHours(1);

    /// <summary>Sikertelen beszúrás után ennyi idő múlva próbálja újra (ugyanazon az üzleti napon).</summary>
    internal static readonly TimeSpan UjraprobaIdokoz = TimeSpan.FromMinutes(1);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var o = beallitasok.Value;
        var zona = o.Zona();
        Tetel[] tetelek =
        [
            new(FeladatTipus.NapiKuldes, o.NapiKuldes, Utemterv.Letrehoz(o.NapiKuldes, zona)),
            new(FeladatTipus.StatuszLekerdezes, o.StatuszLekerdezes, Utemterv.Letrehoz(o.StatuszLekerdezes, zona)),
        ];

        var most = ido.GetUtcNow();
        foreach (var tetel in tetelek)
        {
            Ujraszamol(tetel, most, potlassal: true);
            IndultNaplo(tetel.Tipus, tetel.Cron, o.Idozona, tetel.Esedekes);
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            most = ido.GetUtcNow();
            foreach (var tetel in tetelek.Where(t => t.Esedekes <= most))
            {
                await EsedekesAsync(tetel, most, stoppingToken).ConfigureAwait(false);
            }

            var cel = tetelek.Min(t => t.Esedekes);
            var varakozas = cel is { } c ? c - most : MaxVarakozas;
            varakozas = varakozas < TimeSpan.Zero ? TimeSpan.Zero : varakozas > MaxVarakozas ? MaxVarakozas : varakozas;
            await Task.Delay(varakozas, ido, stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task EsedekesAsync(Tetel tetel, DateTimeOffset most, CancellationToken stoppingToken)
    {
        // Ha az időpont napja már elmúlt (pl. a gép alvása vagy tartós adatbázis-hiba miatt), az a nap kimaradt; a mai,
        // már elmúlt időpontot az induláskori szabály szerint pótolja.
        if (tetel.Terv.Nap(most) != tetel.Nap)
        {
            KimaradtNaplo(tetel.Tipus, tetel.Nap);
            Ujraszamol(tetel, most, potlassal: true);
            if (tetel.Esedekes > most)
            {
                return;
            }
        }

        try
        {
            var id = await repository.UtemezettetBeszurAsync(tetel.Tipus, stoppingToken).ConfigureAwait(false);
            if (id is not { } feladatId)
            {
                MarVoltNaplo(tetel.Tipus, tetel.Nap);
            }
            else if (tetel.Potlas)
            {
                PotolvaNaplo(tetel.Tipus, feladatId, tetel.Nap, tetel.Idopont);
            }
            else
            {
                BeszurvaNaplo(tetel.Tipus, feladatId, tetel.Nap);
            }

            Ujraszamol(tetel, most, potlassal: false);
        }
        catch (Exception ex) when ((ex is DbException or TimeoutException) && !stoppingToken.IsCancellationRequested)
        {
            // Átmeneti adatbázis-hiba (BR-60): ugyanazon az üzleti napon újrapróbálja, a worker nem áll le.
            BeszurasSikertelenNaplo(ex, tetel.Tipus, tetel.Nap, UjraprobaIdokoz);
            tetel.Esedekes = most + UjraprobaIdokoz;
        }
    }

    // A következő időpont. Pótlással (induláskor, kimaradt nap után) az aznap már elmúlt időpont az esedékes.
    private void Ujraszamol(Tetel tetel, DateTimeOffset most, bool potlassal)
    {
        var elmult = potlassal ? tetel.Terv.MaiElmult(most) : null;
        var idopont = elmult ?? tetel.Terv.Kovetkezo(most);
        tetel.Potlas = elmult is not null;
        tetel.Idopont = idopont;
        tetel.Esedekes = idopont;
        if (idopont is { } i)
        {
            tetel.Nap = tetel.Terv.Nap(i);
        }
        else
        {
            NincsTobbNaplo(tetel.Tipus, tetel.Cron);
        }
    }

    [LoggerMessage(EventId = UtemezoEsemenyek.Indult, Level = LogLevel.Information, Message = "Ütemezés: {FeladatTipus} ({Cron}, {Idozona}), első esedékes időpont: {Esedekes}.")]
    private partial void IndultNaplo(FeladatTipus feladatTipus, string cron, string idozona, DateTimeOffset? esedekes);

    [LoggerMessage(EventId = UtemezoEsemenyek.Beszurva, Level = LogLevel.Information, Message = "Ütemezett feladat beszúrva: {FeladatTipus}, {UzletiNap} (KuldesFeladatId {KuldesFeladatId}).")]
    private partial void BeszurvaNaplo(FeladatTipus feladatTipus, int kuldesFeladatId, DateOnly uzletiNap);

    [LoggerMessage(EventId = UtemezoEsemenyek.MarVolt, Level = LogLevel.Information, Message = "A(z) {UzletiNap} napra már van ütemezett {FeladatTipus} feladat; nem szúr be újat.")]
    private partial void MarVoltNaplo(FeladatTipus feladatTipus, DateOnly uzletiNap);

    [LoggerMessage(EventId = UtemezoEsemenyek.Potolva, Level = LogLevel.Warning, Message = "Pótolt ütemezett feladat: {FeladatTipus}, {UzletiNap} (KuldesFeladatId {KuldesFeladatId}); az esedékes időpontban ({Idopont}) a worker nem futott.")]
    private partial void PotolvaNaplo(FeladatTipus feladatTipus, int kuldesFeladatId, DateOnly uzletiNap, DateTimeOffset? idopont);

    [LoggerMessage(EventId = UtemezoEsemenyek.BeszurasSikertelen, Level = LogLevel.Warning, Message = "Az ütemezett {FeladatTipus} feladat beszúrása sikertelen ({UzletiNap}); újrapróba {Ujraproba} múlva.")]
    private partial void BeszurasSikertelenNaplo(Exception ex, FeladatTipus feladatTipus, DateOnly uzletiNap, TimeSpan ujraproba);

    [LoggerMessage(EventId = UtemezoEsemenyek.Kimaradt, Level = LogLevel.Error, Message = "A(z) {UzletiNap} napi ütemezett {FeladatTipus} feladat kimaradt. A következő küldés a BR-10 szerint lefedi az időszakot; státuszlekérdezés kézzel kérhető (FR-10).")]
    private partial void KimaradtNaplo(FeladatTipus feladatTipus, DateOnly uzletiNap);

    [LoggerMessage(EventId = UtemezoEsemenyek.NincsTobbIdopont, Level = LogLevel.Warning, Message = "A(z) {FeladatTipus} cron kifejezésének ({Cron}) nincs több időpontja; ilyen feladat nem lesz ütemezve.")]
    private partial void NincsTobbNaplo(FeladatTipus feladatTipus, string cron);

    private sealed class Tetel(FeladatTipus tipus, string cron, Utemterv terv)
    {
        public FeladatTipus Tipus { get; } = tipus;

        public string Cron { get; } = cron;

        public Utemterv Terv { get; } = terv;

        // A soron következő időpont és üzleti napja; a pótlás jelzi, hogy az időpont induláskor már elmúlt.
        public DateTimeOffset? Idopont { get; set; }

        public DateOnly Nap { get; set; }

        public bool Potlas { get; set; }

        // Mikor kell legközelebb próbálni: az időpont, vagy sikertelen beszúrás után az újrapróba ideje.
        public DateTimeOffset? Esedekes { get; set; }
    }
}

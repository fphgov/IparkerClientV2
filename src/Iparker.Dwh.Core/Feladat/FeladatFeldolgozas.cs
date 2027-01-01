using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Zarolas;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A feladatfeldolgozó egy köre (SPEC 9.4/2, 0.21; FR-19, FR-20, BR-70): a küldési zár várakozás nélkül, a zár alatt a
/// legrégebbi várakozó feladat kivétele, a <c>Parameterek</c> beolvasása, az újravalidálás, a típus végrehajtója és a
/// lezárás. A naplózást a hívó végzi az eredményből. A worker háttérszolgáltatása és a CLI (9.4/6) ugyanezt hívja.
/// </summary>
/// <remarks>
/// Ez a feladatfeldolgozó határa: a végrehajtás bármely hibája a feladatot <see cref="FeladatAllapot.Hibas"/>-ra zárja,
/// a feldolgozó fut tovább. A zár, a kivétel és a lezárás adatbázis-hibája a hívóhoz jut; ha a lezárás marad el, a
/// feladat <see cref="FeladatAllapot.Fut"/> állapotban marad, és a következő induláskor a BR-55 zárja le.
/// </remarks>
public sealed class FeladatFeldolgozas
{
    /// <summary>A leállítás miatt megszakított feladat eredményüzenete.</summary>
    public const string LeallitasUzenet = "A worker leállítása megszakította a végrehajtást; a feladat újra kérhető.";

    private readonly IKuldesiZar _zar;
    private readonly IKuldesFeladatRepository _feladatok;
    private readonly IKuldesLogRepository _kuldesek;
    private readonly Dictionary<FeladatTipus, IFeladatVegrehajto> _vegrehajtok;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a feldolgozót.</summary>
    /// <param name="zar">A küldési zár (BR-70).</param>
    /// <param name="feladatok">A feladatsor.</param>
    /// <param name="kuldesek">A küldések, az újravalidáláshoz.</param>
    /// <param name="vegrehajtok">A típusonkénti végrehajtók; típusonként legfeljebb egy.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az üzleti időzóna (Europe/Budapest).</param>
    /// <exception cref="ArgumentException">Egy típushoz több végrehajtó tartozik.</exception>
    public FeladatFeldolgozas(
        IKuldesiZar zar,
        IKuldesFeladatRepository feladatok,
        IKuldesLogRepository kuldesek,
        IEnumerable<IFeladatVegrehajto> vegrehajtok,
        TimeProvider ido,
        TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(zar);
        ArgumentNullException.ThrowIfNull(feladatok);
        ArgumentNullException.ThrowIfNull(kuldesek);
        ArgumentNullException.ThrowIfNull(vegrehajtok);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _zar = zar;
        _feladatok = feladatok;
        _kuldesek = kuldesek;
        _ido = ido;
        _zona = zona;
        _vegrehajtok = [];
        foreach (var v in vegrehajtok)
        {
            if (!_vegrehajtok.TryAdd(v.Tipus, v))
            {
                throw new ArgumentException($"A(z) {v.Tipus} típushoz több végrehajtó van regisztrálva.", nameof(vegrehajtok));
            }
        }
    }

    /// <summary>Az elutasított feladat eredményüzenete: az okok a <see cref="FeladatHibaOka"/> nevével (rendszerterv 6).</summary>
    /// <param name="okok">Az okok.</param>
    public static string ElutasitasUzenet(IReadOnlyList<FeladatHibaOka> okok)
    {
        ArgumentNullException.ThrowIfNull(okok);
        return "A feladat a végrehajtás előtti ellenőrzéskor érvénytelen (FR-19): " + string.Join(", ", okok) + ".";
    }

    /// <summary>Az egyik kör: legfeljebb egy feladat feldolgozása.</summary>
    /// <param name="workerPeldany">A <c>WorkerPeldany</c>: gépnév és verzió.</param>
    /// <param name="cancellationToken">Megszakítás (a worker leállása).</param>
    /// <exception cref="KuldesiZarHibaException">A zárkérés nem várakozás miatt bukott el.</exception>
    public async Task<FeldolgozasEredmeny> EgyetFeldolgozAsync(string workerPeldany, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(workerPeldany);

        // 0.21: előbb a zár, várakozás nélkül; foglaltnál feladat nem kerül Fut állapotba.
        var zarolas = await _zar.MegszerezAsync(TimeSpan.Zero, cancellationToken).ConfigureAwait(false);
        if (zarolas is null)
        {
            return FeldolgozasEredmeny.ZarFoglalt;
        }

        await using (zarolas.ConfigureAwait(false))
        {
            var feladat = await _feladatok.KovetkezotKiveszAsync(workerPeldany, cancellationToken).ConfigureAwait(false);
            if (feladat is null)
            {
                return FeldolgozasEredmeny.NincsFeladat;
            }

            FeladatKimenet kimenet;
            FeladatLezaras lezaras;
            IReadOnlyList<FeladatHibaOka> okok = [];
            Exception? kivetel = null;
            var lezarasToken = cancellationToken;
            try
            {
                (kimenet, lezaras, okok) = await VegrehajtAsync(feladat, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException ex) when (cancellationToken.IsCancellationRequested)
            {
                // Szabályos leállítás: a feladatot még lezárjuk; a küldés állapotát az indulási ellenőrzés rendezi (BR-55).
                (kimenet, lezaras, kivetel, lezarasToken) =
                    (FeladatKimenet.Megszakitva, FeladatLezaras.Hibas(LeallitasUzenet), ex, CancellationToken.None);
            }
#pragma warning disable CA1031 // A feladatfeldolgozó határa (CLAUDE.md): egy feladat hibája nem állíthatja le a feldolgozót.
            catch (Exception ex)
#pragma warning restore CA1031
            {
                // Az üzenet a felületen látszik: csak a kivétel típusa, a részletek a naplóban (NFR-30).
                (kimenet, lezaras, kivetel) = (
                    FeladatKimenet.Kivetel,
                    FeladatLezaras.Hibas($"Váratlan hiba a végrehajtás közben ({ex.GetType().Name}); a részletek a worker naplójában."),
                    ex);
            }

            var lezarva = await _feladatok.LezarAsync(feladat.Id, lezaras, lezarasToken).ConfigureAwait(false);
            return new FeldolgozasEredmeny.Feldolgozva(feladat, kimenet, lezaras, okok, kivetel, lezarva);
        }
    }

    private static (FeladatKimenet Kimenet, FeladatLezaras Lezaras, IReadOnlyList<FeladatHibaOka> Okok) Elutasitva(IReadOnlyList<FeladatHibaOka> okok) =>
        (FeladatKimenet.Ervenytelen, FeladatLezaras.Hibas(ElutasitasUzenet(okok)), okok);

    private async Task<(FeladatKimenet Kimenet, FeladatLezaras Lezaras, IReadOnlyList<FeladatHibaOka> Okok)> VegrehajtAsync(
        KivettFeladat feladat,
        CancellationToken cancellationToken)
    {
        if (FeladatParameterek.Keres(feladat) is not { } keres)
        {
            return Elutasitva([FeladatHibaOka.HibasParameterek]);
        }

        // FR-19: a worker a végrehajtás előtt újra ellenőriz, a zár alatt, így a döntés és a végrehajtás között nem változik.
        var kuldesek = await _kuldesek.FeladatKuldesekAsync(keres.AdatkorId, cancellationToken).ConfigureAwait(false);
        var validacio = FeladatValidacio.Ellenoriz(keres, kuldesek, UzletiNap.Tegnap(_ido, _zona));
        if (validacio is FeladatValidacioEredmeny.Ervenytelen ervenytelen)
        {
            return Elutasitva(ervenytelen.Okok);
        }

        if (!_vegrehajtok.TryGetValue(keres.Tipus, out var vegrehajto))
        {
            return (
                FeladatKimenet.NincsVegrehajto,
                FeladatLezaras.Hibas($"A(z) {keres.Tipus} feladattípust ez a worker-verzió még nem hajtja végre."),
                []);
        }

        var idoszak = ((FeladatValidacioEredmeny.Ervenyes)validacio).Idoszak;
        var lezaras = await vegrehajto.VegrehajtAsync(new VegrehajtandoFeladat(feladat.Id, keres, idoszak), cancellationToken)
            .ConfigureAwait(false);
        return (FeladatKimenet.Vegrehajtva, lezaras, []);
    }
}

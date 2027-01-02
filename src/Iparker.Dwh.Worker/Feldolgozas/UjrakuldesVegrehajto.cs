using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// Az <c>Ujrakuldes</c> végrehajtója (FR-13, BR-40): az utolsó sikeres küldés időszakát (a feladatfeldolgozó
/// újravalidálása adja) küldi újra, a sorszám és az <c>_n</c> utótag a BR-14 szerint. A DI-regisztráció a DWH SOAP
/// klienssel együtt, a T-2.5-ben.
/// </summary>
/// <param name="folyamat">A küldési folyamat.</param>
/// <param name="logger">A napló.</param>
public sealed class UjrakuldesVegrehajto(KuldesFolyamat folyamat, ILogger<UjrakuldesVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.Ujrakuldes;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);

        // A validáció (FR-19) garantálja az adatkört és az időszakot; hiányuk programhiba.
        var adatkorId = feladat.Keres.AdatkorId
            ?? throw new ArgumentException("Az Ujrakuldes feladatnak adatköre kell legyen (FR-19).", nameof(feladat));
        var idoszak = feladat.Idoszak
            ?? throw new ArgumentException("Az Ujrakuldes feladatnak az utolsó sikeres küldés időszaka kell legyen (BR-40).", nameof(feladat));
        var adatkor = AdatkorLeirok.Osszes.Single(a => a.AdatkorId == adatkorId);

        var eredmeny = await folyamat.KuldAsync(adatkor, idoszak, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
        KuldesEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
        return AdatkorKuldesEredmeny.Lezaras([eredmeny]);
    }
}

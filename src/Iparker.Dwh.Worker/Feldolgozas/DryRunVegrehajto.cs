using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>DryRun</c> végrehajtója (FR-12, SPEC 0.28): a csomagot a megadott vagy a BR-10 szerint számolt időszakra (a
/// feladatfeldolgozó újravalidálása adja) állítja elő, küldés, feltöltés és lánc-módosítás nélkül. A DI-regisztráció a
/// többi küldő végrehajtóval együtt, a T-2.5-ben (a <see cref="KuldesFolyamat"/> a DWH-feltöltőt is kéri).
/// </summary>
/// <param name="folyamat">A küldési folyamat.</param>
/// <param name="logger">A napló.</param>
public sealed class DryRunVegrehajto(KuldesFolyamat folyamat, ILogger<DryRunVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.DryRun;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);

        // A validáció (FR-19) garantálja az adatkört és az időszakot; hiányuk programhiba.
        var adatkorId = feladat.Keres.AdatkorId
            ?? throw new ArgumentException("A DryRun feladatnak adatköre kell legyen (FR-19).", nameof(feladat));
        var idoszak = feladat.Idoszak
            ?? throw new ArgumentException("A DryRun feladatnak időszaka kell legyen (FR-12).", nameof(feladat));
        var adatkor = AdatkorLeirok.Osszes.Single(a => a.AdatkorId == adatkorId);

        var eredmeny = await folyamat.DryRunAsync(adatkor, idoszak, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
        DryRunEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
        return eredmeny.Lezaras;
    }
}

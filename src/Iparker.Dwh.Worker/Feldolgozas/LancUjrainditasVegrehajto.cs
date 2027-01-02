using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>LancUjrainditas</c> végrehajtója (FR-14, BR-33, SPEC 0.28): azonnal küld a feladatfeldolgozó újravalidálásakor
/// számolt időszakra (BR-10), az előző checksum helyett a lánckezdővel. A DI-regisztráció a DWH SOAP klienssel együtt, a
/// T-2.5-ben.
/// </summary>
/// <param name="folyamat">A küldési folyamat.</param>
/// <param name="logger">A napló.</param>
public sealed class LancUjrainditasVegrehajto(KuldesFolyamat folyamat, ILogger<LancUjrainditasVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.LancUjrainditas;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);

        // A validáció (FR-19) garantálja az adatkört és az időszakot; hiányuk programhiba.
        var adatkorId = feladat.Keres.AdatkorId
            ?? throw new ArgumentException("A LancUjrainditas feladatnak adatköre kell legyen (FR-19).", nameof(feladat));
        var idoszak = feladat.Idoszak
            ?? throw new ArgumentException("A LancUjrainditas feladatnak számolt időszaka kell legyen (BR-10).", nameof(feladat));
        var adatkor = AdatkorLeirok.Osszes.Single(a => a.AdatkorId == adatkorId);

        var eredmeny = await folyamat.LancUjrainditasAsync(adatkor, idoszak, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
        KuldesEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
        return AdatkorKuldesEredmeny.Lezaras([eredmeny]);
    }
}

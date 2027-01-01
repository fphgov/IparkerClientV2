using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>KuldesLezarasa</c> végrehajtója (FR-15): a megszakadt (901) küldés kézi lezárása elvetettként (902). A döntés a
/// <see cref="MegszakadtKuldesLezaras"/>-ban; az indoklás a <c>KuldesLogEsemeny</c>-be kerül, a naplóba nem.
/// </summary>
/// <param name="lezaras">A lezárás.</param>
/// <param name="logger">A napló.</param>
public sealed class KuldesLezarasaVegrehajto(MegszakadtKuldesLezaras lezaras, ILogger<KuldesLezarasaVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.KuldesLezarasa;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);

        // A validáció (FR-19, SPEC 0.11) a KuldesLogId-t kötelezőnek ellenőrzi.
        if (feladat.Keres.KuldesLogId is not { } kuldesLogId)
        {
            return FeladatLezaras.Hibas("A kézi lezáráshoz (FR-15) a küldés azonosítója kötelező.");
        }

        var eredmeny = await lezaras.LezarAsync(kuldesLogId, feladat.Keres.Indoklas, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
        KuldesLezarasEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
        return eredmeny.Lezaras();
    }
}

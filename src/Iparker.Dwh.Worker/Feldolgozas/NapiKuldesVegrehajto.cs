using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kuldes;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>NapiKuldes</c> végrehajtója (FR-01, FR-02): adatkörönként, egymástól függetlenül küld; a feladat hibás, ha
/// bármelyik adatkör nem zárult rendben. A DI-regisztráció a DWH SOAP klienssel együtt, a T-2.5-ben.
/// </summary>
/// <param name="folyamat">A küldési folyamat.</param>
/// <param name="logger">A napló.</param>
public sealed class NapiKuldesVegrehajto(KuldesFolyamat folyamat, ILogger<NapiKuldesVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.NapiKuldes;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);

        // Adatkör nélkül mindkettő (FR-19, pontosítás 0.11).
        var adatkorok = feladat.Keres.AdatkorId is { } id
            ? [AdatkorLeirok.Osszes.Single(a => a.AdatkorId == id)]
            : AdatkorLeirok.Osszes;
        var eredmenyek = new List<AdatkorKuldesEredmeny>();
        foreach (var adatkor in adatkorok)
        {
            var eredmeny = await folyamat.NapiAsync(adatkor, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);

            // BR-51: a küldés előtti státuszlekérdezések.
            foreach (var statusz in eredmeny.Statuszok ?? [])
            {
                StatuszEsemenyek.Naploz(logger, feladat.KuldesFeladatId, statusz);
            }

            KuldesEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
            eredmenyek.Add(eredmeny);
        }

        return AdatkorKuldesEredmeny.Lezaras(eredmenyek);
    }
}

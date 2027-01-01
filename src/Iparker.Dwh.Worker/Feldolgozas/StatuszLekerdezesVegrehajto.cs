using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Statusz;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>StatuszLekerdezes</c> végrehajtója: az ütemezett esti lekérdezés (FR-03, D-17) minden függő (3, 0) küldésre,
/// a feladat adatkörére szűrve; ami utána is függő, arról <see cref="StatuszEsemenyek.EsteIsFuggo"/> (FR-46). A kézi
/// kérés (FR-10) egy megadott küldésre (<c>KuldesLogId</c>) vagy az összes függőre szól, FR-46 esemény nélkül. A
/// DI-regisztráció a DWH SOAP klienssel együtt, a T-2.5-ben.
/// </summary>
/// <param name="statusz">A státuszlekérdezés.</param>
/// <param name="logger">A napló.</param>
public sealed class StatuszLekerdezesVegrehajto(IStatuszLekerdezes statusz, ILogger<StatuszLekerdezesVegrehajto> logger) : IFeladatVegrehajto
{
    /// <summary>A lezárás üzenete, ha a megadott küldés a végrehajtáskor már nem függő vagy nincs meg.</summary>
    public const string NemFuggoUzenet = "A megadott küldés nem függő (3, 0), a státusza nem kérdezhető le (FR-10).";

    public FeladatTipus Tipus => FeladatTipus.StatuszLekerdezes;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);
        IReadOnlyList<StatuszLekerdezesEredmeny> eredmenyek;
        if (feladat.Keres.KuldesLogId is { } kuldesLogId)
        {
            // FR-10: egy megadott küldés; a validáció (FR-19) szerint függő, documentId-val.
            var egy = await statusz.EgyetAsync(kuldesLogId, feladat.Keres.AdatkorId, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
            if (egy is null)
            {
                return FeladatLezaras.Hibas(NemFuggoUzenet, kuldesLogId);
            }

            eredmenyek = [egy];
        }
        else
        {
            eredmenyek = await statusz.FuggoketAsync(feladat.Keres.AdatkorId, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
        }

        foreach (var eredmeny in eredmenyek)
        {
            StatuszEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
        }

        if (feladat.Keres.Forras == FeladatForras.Utemezett)
        {
            StatuszEsemenyek.EsteIsFuggoNaploz(logger, feladat.KuldesFeladatId, eredmenyek);
        }

        return StatuszLekerdezesEredmeny.Lezaras(eredmenyek);
    }
}

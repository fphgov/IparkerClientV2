using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Statusz;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>StatuszLekerdezes</c> végrehajtója: az ütemezett esti lekérdezés (FR-03, D-17) minden függő (3, 0) küldésre,
/// a feladat adatkörére szűrve; ami utána is függő, arról <see cref="StatuszEsemenyek.EsteIsFuggo"/> (FR-46). A kézi,
/// egy küldésre szóló kérés (FR-10) a T-3.11-ben. A DI-regisztráció a DWH SOAP klienssel együtt, a T-2.5-ben.
/// </summary>
/// <param name="statusz">A státuszlekérdezés.</param>
/// <param name="logger">A napló.</param>
public sealed class StatuszLekerdezesVegrehajto(IStatuszLekerdezes statusz, ILogger<StatuszLekerdezesVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.StatuszLekerdezes;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);
        if (feladat.Keres.KuldesLogId is not null)
        {
            return FeladatLezaras.Hibas("Az egy küldésre szóló kézi státuszlekérdezést (FR-10) ez a worker-verzió még nem hajtja végre.");
        }

        var eredmenyek = await statusz.FuggoketAsync(feladat.Keres.AdatkorId, feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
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

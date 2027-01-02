using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>LancIgazitas</c> végrehajtója (FR-21, BR-59d): <c>ElonezetFeladatId</c> nélkül előnézet, vele a hivatkozott
/// előnézet végrehajtása. A döntés a <see cref="KeziLancIgazitas"/>-ban; az indoklás a <c>KuldesLogEsemeny</c>-be és az
/// <c>ERRORS</c>-ba kerül, a naplóba nem.
/// </summary>
/// <param name="lancIgazitas">A lánc-igazítás.</param>
/// <param name="logger">A napló.</param>
public sealed class LancIgazitasVegrehajto(KeziLancIgazitas lancIgazitas, ILogger<LancIgazitasVegrehajto> logger) : IFeladatVegrehajto
{
    public FeladatTipus Tipus => FeladatTipus.LancIgazitas;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);
        var eredmeny = await lancIgazitas.VegrehajtAsync(feladat, cancellationToken).ConfigureAwait(false);
        LancIgazitasEsemenyek.Naploz(logger, feladat.KuldesFeladatId, eredmeny);
        return eredmeny.Lezaras();
    }
}

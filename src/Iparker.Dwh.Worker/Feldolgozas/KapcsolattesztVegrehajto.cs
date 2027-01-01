using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kapcsolatteszt;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Feldolgozas;

/// <summary>
/// A <c>Kapcsolatteszt</c> végrehajtója (FR-16, 0.27): lefuttatja a <see cref="KapcsolattesztFuttatas"/>-t, az
/// eredményt a példány <c>WorkerAllapot.UtolsoKapcsolatteszt</c> oszlopába írja (FR-34), és lépésenként naplóz. A
/// DI-regisztráció a DWH SOAP klienssel (<c>IDwhStatusz</c>) együtt, a T-2.5-ben.
/// </summary>
/// <param name="futtatas">A kapcsolatteszt.</param>
/// <param name="repo">Az eredmény tára.</param>
/// <param name="peldany">A példány neve (a <c>WorkerAllapot.Peldany</c>).</param>
/// <param name="logger">A napló.</param>
public sealed class KapcsolattesztVegrehajto(
    KapcsolattesztFuttatas futtatas,
    IKapcsolattesztRepository repo,
    string peldany,
    ILogger<KapcsolattesztVegrehajto> logger) : IFeladatVegrehajto
{
    /// <summary>Az eredményüzenet kiegészítése, ha a példánynak még nincs <c>WorkerAllapot</c> sora.</summary>
    public const string NincsMentveUzenet = " (Az eredmény nem került a WorkerAllapot-ba: a példánynak még nincs sora.)";

    public FeladatTipus Tipus => FeladatTipus.Kapcsolatteszt;

    public async Task<FeladatLezaras> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);
        var eredmeny = await futtatas.FuttatAsync(feladat.KuldesFeladatId, cancellationToken).ConfigureAwait(false);
        foreach (var lepes in eredmeny.Lepesek)
        {
            KapcsolattesztEsemenyek.Naploz(logger, feladat.KuldesFeladatId, lepes);
        }

        var lezaras = eredmeny.Lezaras();
        if (!await repo.EredmenytMentAsync(peldany, eredmeny.Json(), cancellationToken).ConfigureAwait(false))
        {
            KapcsolattesztEsemenyek.NincsMentveNaploz(logger, feladat.KuldesFeladatId, peldany);
            lezaras = lezaras with { Uzenet = lezaras.Uzenet + NincsMentveUzenet };
        }

        return lezaras;
    }
}

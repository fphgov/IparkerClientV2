using Iparker.Dwh.Core.Allapot;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Megszakadt (901) küldés kézi lezárása elvetettként (902), hogy a lánc továbbléphessen (FR-15, SPEC 6.9). A váltás az
/// állapotgépen át megy, <see cref="ValtasForrasa.AdminLezaras"/> forrással; az esemény üzenete az indoklás (NFR-15).
/// IO-mentes.
/// </summary>
/// <param name="kuldesek">A küldések.</param>
/// <param name="allapotGep">Az állapotgép (BR-52, BR-53).</param>
public sealed class MegszakadtKuldesLezaras(IKuldesLogRepository kuldesek, AllapotGep allapotGep)
{
    private readonly IKuldesLogRepository _kuldesek = kuldesek ?? throw new ArgumentNullException(nameof(kuldesek));
    private readonly AllapotGep _allapotGep = allapotGep ?? throw new ArgumentNullException(nameof(allapotGep));

    /// <summary>Az esemény üzenete: rögzített előtag és az indoklás.</summary>
    /// <param name="indoklas">A kérő indoklása.</param>
    public static string EsemenyUzenet(string? indoklas) =>
        string.IsNullOrWhiteSpace(indoklas) ? "Kézi lezárás (FR-15)." : "Kézi lezárás (FR-15). Indoklás: " + indoklas.Trim();

    /// <summary>Lezárja a küldést.</summary>
    /// <param name="kuldesLogId">A küldés.</param>
    /// <param name="indoklas">A kérő indoklása (FR-15: kötelező; a validáció ellenőrzi).</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat (a <c>KuldesLogEsemeny</c>-hez).</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    public async Task<KuldesLezarasEredmeny> LezarAsync(int kuldesLogId, string? indoklas, int kuldesFeladatId, CancellationToken cancellationToken)
    {
        var kuldes = await _kuldesek.LekerAsync(kuldesLogId, cancellationToken).ConfigureAwait(false);
        if (kuldes is null)
        {
            return new(kuldesLogId, KuldesLezarasKimenet.NincsKuldes, null);
        }

        if (!AllapotGep.Megengedett(kuldes.FolyamatStatuszId, Elvetve, ValtasForrasa.AdminLezaras))
        {
            return new(kuldesLogId, KuldesLezarasKimenet.NemZarhatoLe, kuldes.FolyamatStatuszId);
        }

        var valtas = _allapotGep.Valt(kuldesLogId, kuldes.FolyamatStatuszId, Elvetve, ValtasForrasa.AdminLezaras, EsemenyUzenet(indoklas), kuldesFeladatId)!;
        try
        {
            await _kuldesek.AllapototValtAsync(valtas, null, cancellationToken).ConfigureAwait(false);
        }
        catch (AllapotUtkozesException)
        {
            // A küldés állapota a beolvasás óta megváltozott (BR-53): nem zárjuk le, az admin újra dönthet.
            var most = await _kuldesek.LekerAsync(kuldesLogId, cancellationToken).ConfigureAwait(false);
            return new(kuldesLogId, KuldesLezarasKimenet.NemZarhatoLe, most?.FolyamatStatuszId);
        }

        return new(kuldesLogId, KuldesLezarasKimenet.Lezarva, Elvetve);
    }
}

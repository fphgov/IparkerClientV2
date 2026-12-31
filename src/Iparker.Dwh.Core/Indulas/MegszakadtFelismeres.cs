using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Zarolas;

namespace Iparker.Dwh.Core.Indulas;

/// <summary>
/// A megszakadt küldések felismerése a worker indulásakor (BR-55, FR-06, NFR-21). A küldési zár (BR-70) alatt fut: ha a
/// zár megvan, más küldési művelet nem fut, így a <see cref="FeladatAllapot.Fut"/> feladatok és az 1-es, 2-es állapotú
/// küldések gazdája egy leállt worker volt. A feladatok <see cref="FeladatAllapot.Hibas"/>, a küldések 901 állapotba
/// kerülnek, az állapotgépen át, eseménnyel (BR-52). Foglalt zárnál semmi nem változik; a következő futás dönt.
/// </summary>
/// <remarks>
/// A 2-es állapotból jött 901 a láncot admin döntésig blokkolja, amíg a csomagnév szerinti lekérdezés (NY-19) nem érhető el.
/// </remarks>
public sealed class MegszakadtFelismeres
{
    /// <summary>A lezárt feladatok eredményüzenete és a 901-es váltás eseményüzenete.</summary>
    public const string Uzenet = "A worker leállt a végrehajtás közben; az újrainduláskor megszakadtnak jelölve (BR-55).";

    private readonly IKuldesiZar _zar;
    private readonly IKuldesLogRepository _kuldesek;
    private readonly IKuldesFeladatRepository _feladatok;
    private readonly AllapotGep _allapotGep;

    /// <summary>Létrehozza a felismerőt.</summary>
    public MegszakadtFelismeres(
        IKuldesiZar zar,
        IKuldesLogRepository kuldesek,
        IKuldesFeladatRepository feladatok,
        AllapotGep allapotGep)
    {
        ArgumentNullException.ThrowIfNull(zar);
        ArgumentNullException.ThrowIfNull(kuldesek);
        ArgumentNullException.ThrowIfNull(feladatok);
        ArgumentNullException.ThrowIfNull(allapotGep);
        _zar = zar;
        _kuldesek = kuldesek;
        _feladatok = feladatok;
        _allapotGep = allapotGep;
    }

    /// <summary>Lefuttatja a felismerést.</summary>
    /// <param name="varakozas">Legfeljebb ennyit vár a zárra.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    public async Task<MegszakadtFelismeresEredmeny> FelismerAsync(TimeSpan varakozas, CancellationToken cancellationToken)
    {
        var zarolas = await _zar.MegszerezAsync(varakozas, cancellationToken).ConfigureAwait(false);
        if (zarolas is null)
        {
            return MegszakadtFelismeresEredmeny.ZarFoglalt;
        }

        await using (zarolas.ConfigureAwait(false))
        {
            var feladatok = await _feladatok.FutokatLezarAsync(Uzenet, cancellationToken).ConfigureAwait(false);

            var megszakadtak = new List<MegszakadtKuldes>();
            var utkozottek = new List<int>();
            foreach (var kuldes in await _kuldesek.HelyiFolyamatbanAsync(cancellationToken).ConfigureAwait(false))
            {
                var valtas = _allapotGep.Valt(
                    kuldes.Id,
                    kuldes.FolyamatStatuszId,
                    FolyamatStatusz.Megszakadt,
                    ValtasForrasa.MegszakadtFelismeres,
                    Uzenet);
                if (valtas is null)
                {
                    continue;
                }

                try
                {
                    await _kuldesek.AllapototValtAsync(valtas, null, cancellationToken).ConfigureAwait(false);
                    megszakadtak.Add(new MegszakadtKuldes(kuldes.Id, kuldes.AdatkorId, kuldes.FolyamatStatuszId));
                }
                catch (AllapotUtkozesException)
                {
                    // A zár alatt csak a zárat nem ismerő régi kliens válthat (BR-71); az ő állapota marad érvényben.
                    utkozottek.Add(kuldes.Id);
                }
            }

            return new MegszakadtFelismeresEredmeny(false, feladatok, megszakadtak, utkozottek);
        }
    }
}

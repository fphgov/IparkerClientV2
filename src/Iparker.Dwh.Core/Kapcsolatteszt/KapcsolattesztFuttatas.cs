namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt (FR-16, 0.27): a lépések sorban, mindegyik saját időkorláttal; egy lépés hibája nem állítja meg a
/// többit. Csak olvas: küldési állapotot nem vált. IO-mentes; a próbák az Infrastructure-ben és a
/// <see cref="DwhKapcsolatProba"/>-ban.
/// </summary>
public sealed class KapcsolattesztFuttatas
{
    /// <summary>Egy lépés időkorlátja (rögzített, 0.27).</summary>
    public static readonly TimeSpan LepesIdokorlat = TimeSpan.FromSeconds(30);

    private readonly List<IKapcsolatProba> _probak;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a kapcsolattesztet.</summary>
    /// <param name="probak">A próbák; minden <see cref="KapcsolattesztLepes"/>-hez pontosan egy.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az időpont zónája (Europe/Budapest).</param>
    /// <exception cref="ArgumentException">Egy lépéshez nincs próba, vagy több is van.</exception>
    public KapcsolattesztFuttatas(IEnumerable<IKapcsolatProba> probak, TimeProvider ido, TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(probak);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        var lista = probak.OrderBy(p => p.Lepes).ToList();
        if (!lista.Select(p => p.Lepes).SequenceEqual(Enum.GetValues<KapcsolattesztLepes>()))
        {
            throw new ArgumentException("A kapcsolatteszt minden lépéséhez pontosan egy próba kell (FR-16).", nameof(probak));
        }

        _probak = lista;
        _ido = ido;
        _zona = zona;
    }

    /// <summary>Lefuttatja a lépéseket.</summary>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="cancellationToken">Megszakítás (a worker leállása); továbbengedi.</param>
    public async Task<KapcsolattesztEredmeny> FuttatAsync(int kuldesFeladatId, CancellationToken cancellationToken)
    {
        var kezdet = TimeZoneInfo.ConvertTime(_ido.GetUtcNow(), _zona);
        var lepesek = new List<LepesEredmeny>(_probak.Count);
        foreach (var proba in _probak)
        {
            lepesek.Add(await LepesAsync(proba, cancellationToken).ConfigureAwait(false));
        }

        return new KapcsolattesztEredmeny(kezdet, kuldesFeladatId, lepesek);
    }

    private async Task<LepesEredmeny> LepesAsync(IKapcsolatProba proba, CancellationToken cancellationToken)
    {
        var indulas = _ido.GetTimestamp();
        using var idokorlat = new CancellationTokenSource(LepesIdokorlat, _ido);
        using var osszekotott = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, idokorlat.Token);
        ProbaEredmeny eredmeny;
        try
        {
            eredmeny = await proba.ProbaAsync(osszekotott.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (idokorlat.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            // A lépés időkorlátja: a szolgáltatás nem válaszolt időben; a többi lépés fut tovább.
            eredmeny = ProbaEredmeny.Hiba($"Időtúllépés ({LepesIdokorlat.TotalSeconds:0} mp).");
        }

        var ms = (long)_ido.GetElapsedTime(indulas).TotalMilliseconds;
        return new LepesEredmeny(proba.Lepes, eredmeny.Rendben, ms, eredmeny.Uzenet);
    }
}

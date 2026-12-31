namespace Iparker.Dwh.Core.Ertesites;

/// <summary>
/// Egy értesítő levél (SPEC 5.4). Sima szöveg; személyes adat (állománytartalom, deperszonalizálás előtti mező) és titok
/// nem kerülhet bele (NFR-11, NFR-10).
/// </summary>
public sealed record ErtesitesUzenet
{
    /// <summary>Létrehozza és ellenőrzi az értesítést.</summary>
    /// <param name="targy">A levél tárgya; nem üres, egysoros.</param>
    /// <param name="szoveg">A levél szövege.</param>
    /// <param name="cimzettek">A címzettcsoportok; legalább egy.</param>
    public ErtesitesUzenet(string targy, string szoveg, IReadOnlyCollection<ErtesitesCimzett> cimzettek)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targy);
        ArgumentNullException.ThrowIfNull(szoveg);
        ArgumentNullException.ThrowIfNull(cimzettek);
        if (targy.Contains('\r', StringComparison.Ordinal) || targy.Contains('\n', StringComparison.Ordinal))
        {
            throw new ArgumentException("A tárgy nem tartalmazhat sortörést.", nameof(targy));
        }

        if (cimzettek.Count == 0)
        {
            throw new ArgumentException("Legalább egy címzettcsoport kell.", nameof(cimzettek));
        }

        if (cimzettek.Any(c => !Enum.IsDefined(c)))
        {
            throw new ArgumentOutOfRangeException(nameof(cimzettek), "Ismeretlen címzettcsoport.");
        }

        Targy = targy;
        Szoveg = szoveg;
        Cimzettek = [.. cimzettek.Distinct().Order()];
    }

    /// <summary>A levél tárgya.</summary>
    public string Targy { get; }

    /// <summary>A levél szövege.</summary>
    public string Szoveg { get; }

    /// <summary>A címzettcsoportok, ismétlés nélkül, rendezve.</summary>
    public IReadOnlyList<ErtesitesCimzett> Cimzettek { get; }
}

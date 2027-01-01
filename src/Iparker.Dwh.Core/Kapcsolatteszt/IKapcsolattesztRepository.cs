namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>A kapcsolatteszt adatbázis-igényei (FR-16, SPEC 8.2 <c>WorkerAllapot</c>, 0.27).</summary>
public interface IKapcsolattesztRepository
{
    /// <summary>
    /// A legutóbbi (legnagyobb azonosítójú) küldés, amelynek van DWH <c>documentId</c>-ja, adatkörtől és állapottól
    /// függetlenül; ilyen küldés nélkül <see langword="null"/>.
    /// </summary>
    Task<IsmertDokumentum?> UtolsoDokumentumAsync(CancellationToken cancellationToken);

    /// <summary>
    /// A példány <c>WorkerAllapot.UtolsoKapcsolatteszt</c> oszlopának írása; a többi oszlop változatlan (0.23).
    /// </summary>
    /// <param name="peldany">A példány neve.</param>
    /// <param name="json">A <see cref="KapcsolattesztEredmeny.Json"/> értéke.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>Hamis, ha a példánynak még nincs sora (az első szívverés előtt).</returns>
    Task<bool> EredmenytMentAsync(string peldany, string json, CancellationToken cancellationToken);
}

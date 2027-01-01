namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// A csomagtár (<c>KuldesCsomag</c>, D-11, SPEC 8.2): az elküldött és a dry-run csomagok, a felületről letölthetők. A
/// megőrzés szerinti takarítás a T-2.9-ben (NY-14).
/// </summary>
public interface ICsomagtar
{
    /// <summary>Elmenti a csomagot.</summary>
    /// <param name="kuldesLogId">A küldés; dry-runnál <see langword="null"/>.</param>
    /// <param name="kuldesFeladatId">A csomagot előállító feladat.</param>
    /// <param name="fajlnev">A csomagnév (BR-05).</param>
    /// <param name="tartalom">A tar.gz bájtjai.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task MentAsync(int? kuldesLogId, int kuldesFeladatId, string fajlnev, ReadOnlyMemory<byte> tartalom, CancellationToken cancellationToken);
}

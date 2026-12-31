namespace Iparker.Dwh.Core.Ertesites;

/// <summary>
/// Értesítő levél küldése (SPEC 5.4, 7.4). Mellékes szolgáltatás: a hibája soha nem szakíthatja meg a küldést (NFR-23,
/// R-20), ezért nem dob kivételt, hanem <see cref="ErtesitesKimenet.Sikertelen"/> eredményt ad, és naplóz.
/// </summary>
public interface IErtesito
{
    /// <summary>Elküldi az értesítést a csoportok címeire.</summary>
    /// <exception cref="OperationCanceledException">Csak ha a hívó <paramref name="cancellationToken"/>-je szakította meg.</exception>
    Task<ErtesitesEredmeny> KuldAsync(ErtesitesUzenet uzenet, CancellationToken cancellationToken);
}

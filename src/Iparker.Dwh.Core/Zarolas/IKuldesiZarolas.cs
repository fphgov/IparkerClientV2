namespace Iparker.Dwh.Core.Zarolas;

/// <summary>
/// Egy megszerzett küldési zár (BR-70). Amíg él, más nem kaphatja meg; az eldobás elengedi. Ha a tartó folyamat elhal,
/// az adatbázis a munkamenettel együtt a zárat is elengedi.
/// </summary>
public interface IKuldesiZarolas : IAsyncDisposable
{
}

using System.Data.Common;

namespace Iparker.Dwh.Infrastructure.Adatbazis;

/// <summary>Megnyitott kapcsolat az IPARKER adatbázishoz (<c>ConnectionStrings:Iparker</c>, SPEC 10).</summary>
public interface IDbKapcsolatGyar
{
    /// <summary>Új, megnyitott kapcsolat; a hívó zárja le.</summary>
    Task<DbConnection> MegnyitAsync(CancellationToken cancellationToken);
}

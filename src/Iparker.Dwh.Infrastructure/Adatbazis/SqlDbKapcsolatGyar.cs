using System.Data.Common;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Adatbazis;

/// <summary>SQL Server kapcsolat a kapcsolati karakterláncból. A karakterlánc titok: nem kerülhet naplóba (NFR-10, NFR-30).</summary>
public sealed class SqlDbKapcsolatGyar : IDbKapcsolatGyar
{
    private readonly string _kapcsolatiKarakterlanc;

    public SqlDbKapcsolatGyar(string kapcsolatiKarakterlanc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(kapcsolatiKarakterlanc);
        _kapcsolatiKarakterlanc = kapcsolatiKarakterlanc;
    }

    public async Task<DbConnection> MegnyitAsync(CancellationToken cancellationToken)
    {
        var kapcsolat = new SqlConnection(_kapcsolatiKarakterlanc);
        try
        {
            await kapcsolat.OpenAsync(cancellationToken).ConfigureAwait(false);
            return kapcsolat;
        }
        catch
        {
            await kapcsolat.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }
}

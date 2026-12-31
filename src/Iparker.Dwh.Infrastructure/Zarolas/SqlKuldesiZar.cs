using System.Data;
using System.Data.Common;
using Dapper;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Microsoft.Data.SqlClient;

namespace Iparker.Dwh.Infrastructure.Zarolas;

/// <summary>
/// A küldési zár SQL Serveren (BR-70): <c>sp_getapplock</c> az <see cref="KuldesiZar.Eroforras"/> erőforráson, kizárólagos
/// módban, munkamenet-tulajdonossal. A küldés hosszú (Deperson, feltöltés), ezért nem tranzakcióhoz kötött: a zár egy saját,
/// a zárolás végéig nyitva tartott kapcsolaton él.
/// </summary>
public sealed class SqlKuldesiZar : IKuldesiZar
{
    // A parancs időkorlátja a zárvárakozás fölött ennyivel több, hogy a várakozást ne a kliens szakítsa meg.
    private const int ParancsTartalekMp = 30;

    private readonly IDbKapcsolatGyar _kapcsolatGyar;

    public SqlKuldesiZar(IDbKapcsolatGyar kapcsolatGyar)
    {
        ArgumentNullException.ThrowIfNull(kapcsolatGyar);
        _kapcsolatGyar = kapcsolatGyar;
    }

    public async Task<IKuldesiZarolas?> MegszerezAsync(TimeSpan varakozas, CancellationToken cancellationToken)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(varakozas, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(varakozas, TimeSpan.FromMilliseconds(int.MaxValue));

        var kapcsolat = await _kapcsolatGyar.MegnyitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            var parameterek = new DynamicParameters();
            parameterek.Add("Resource", KuldesiZar.Eroforras, DbType.String, size: 255);
            parameterek.Add("LockMode", "Exclusive", DbType.String, size: 32);
            parameterek.Add("LockOwner", "Session", DbType.String, size: 32);
            parameterek.Add("LockTimeout", (int)varakozas.TotalMilliseconds, DbType.Int32);
            parameterek.Add("Eredmeny", dbType: DbType.Int32, direction: ParameterDirection.ReturnValue);

            await kapcsolat.ExecuteAsync(new CommandDefinition(
                "sp_getapplock",
                parameterek,
                commandType: CommandType.StoredProcedure,
                commandTimeout: (int)Math.Ceiling(varakozas.TotalSeconds) + ParancsTartalekMp,
                cancellationToken: cancellationToken)).ConfigureAwait(false);

            var kod = parameterek.Get<int>("Eredmeny");
            switch (kod)
            {
                case 0 or 1:
                    return new Zarolas(kapcsolat);
                case -1:
                    await kapcsolat.DisposeAsync().ConfigureAwait(false);
                    return null;
                default:
                    throw new KuldesiZarHibaException(kod);
            }
        }
        catch
        {
            await kapcsolat.DisposeAsync().ConfigureAwait(false);
            throw;
        }
    }

    /// <summary>A megszerzett zár; eldobáskor elengedi, és lezárja a kapcsolatot.</summary>
    private sealed class Zarolas(DbConnection kapcsolat) : IKuldesiZarolas
    {
        private DbConnection? _kapcsolat = kapcsolat;

        public async ValueTask DisposeAsync()
        {
            var k = Interlocked.Exchange(ref _kapcsolat, null);
            if (k is null)
            {
                return;
            }

            try
            {
                if (k.State == ConnectionState.Open && !await ElengedAsync(k).ConfigureAwait(false))
                {
                    Eldob(k);
                }
            }
            catch (DbException)
            {
                // A kapcsolat megszakadt (pl. a munkamenetet leállították): a zár a munkamenettel együtt felszabadult.
                // A fizikai kapcsolat a poolba nem kerülhet vissza.
                Eldob(k);
            }
            finally
            {
                await k.DisposeAsync().ConfigureAwait(false);
            }
        }

        // A poolba visszatérő kapcsolat munkamenete nem ér véget azonnal, ezért a zárat kifejezetten el kell engedni.
        private static async Task<bool> ElengedAsync(DbConnection k)
        {
            var parameterek = new DynamicParameters();
            parameterek.Add("Resource", KuldesiZar.Eroforras, DbType.String, size: 255);
            parameterek.Add("LockOwner", "Session", DbType.String, size: 32);
            parameterek.Add("Eredmeny", dbType: DbType.Int32, direction: ParameterDirection.ReturnValue);

            await k.ExecuteAsync(new CommandDefinition(
                "sp_releaseapplock",
                parameterek,
                commandType: CommandType.StoredProcedure,
                cancellationToken: CancellationToken.None)).ConfigureAwait(false);

            return parameterek.Get<int>("Eredmeny") == 0;
        }

        // Ha az elengedés nem sikerült, a fizikai kapcsolatot el kell dobni, hogy a munkamenete (és vele a zár) véget érjen.
        private static void Eldob(DbConnection k)
        {
            if (k is SqlConnection sql)
            {
                SqlConnection.ClearPool(sql);
            }
        }
    }
}

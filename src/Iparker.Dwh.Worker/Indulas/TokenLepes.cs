using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Worker.Beallitasok;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// A DWH token lejáratának ellenőrzése induláskor (SPEC 7.1, FR-43). A formátumot a konfiguráció ellenőrzése már
/// igazolta; lejárt token mellett a worker elindul (a szívverés és a felület lássa az állapotot), de riasztási pontot ír.
/// A napi ellenőrzés és az e-mail a T-3.14 és a T-3.15 dolga.
/// </summary>
internal sealed partial class TokenLepes(
    IOptions<DwhOptions> dwh,
    IOptions<ErtesitesOptions> ertesites,
    TimeProvider ido,
    ILogger<TokenLepes> logger) : IIndulasiLepes
{
    public Task VegrehajtAsync(CancellationToken cancellationToken)
    {
        var lejarat = DwhToken.Lejarat(dwh.Value.Token);
        var most = ido.GetUtcNow();
        var kuszob = ertesites.Value.FigyelmeztetesiNapok()[0];
        var napok = DwhToken.HatralevoNapok(lejarat, most);

        switch (DwhToken.Allapot(lejarat, most, kuszob))
        {
            case TokenAllapot.Lejart:
                LejartNaplo(lejarat);
                break;
            case TokenAllapot.HamarosanLejar:
                HamarosanNaplo(lejarat, napok);
                break;
            default:
                ErvenyesNaplo(lejarat, napok);
                break;
        }

        return Task.CompletedTask;
    }

    [LoggerMessage(
        EventId = IndulasEsemenyek.TokenLejart,
        Level = LogLevel.Error,
        Message = "A DWH token lejárt ({TokenLejarat}): a gateway-hívások hitelesítési hibával buknak. Új tokent kell igényelni és beállítani (Dwh:Token, SPEC 14.3).")]
    private partial void LejartNaplo(DateTimeOffset tokenLejarat);

    [LoggerMessage(
        EventId = IndulasEsemenyek.TokenHamarosanLejar,
        Level = LogLevel.Warning,
        Message = "A DWH token {NapHatra} nap múlva lejár ({TokenLejarat}); az új tokent még a lejárat előtt be kell állítani (Dwh:Token, SPEC 14.3).")]
    private partial void HamarosanNaplo(DateTimeOffset tokenLejarat, int napHatra);

    [LoggerMessage(
        EventId = IndulasEsemenyek.TokenErvenyes,
        Level = LogLevel.Information,
        Message = "A DWH token érvényes, lejárat: {TokenLejarat} ({NapHatra} nap).")]
    private partial void ErvenyesNaplo(DateTimeOffset tokenLejarat, int napHatra);
}

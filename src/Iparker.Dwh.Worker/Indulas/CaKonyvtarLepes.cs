using Iparker.Dwh.Infrastructure.Tls;

namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// A gateway CA-könyvtárának betöltése induláskor (BR-65b): hiányzó, üres vagy olvashatatlan könyvtárnál a worker nem
/// indul, és nem csak az első gateway-hívásnál derül ki a hiba.
/// </summary>
internal sealed partial class CaKonyvtarLepes(IServiceProvider services, ILogger<CaKonyvtarLepes> logger) : IIndulasiLepes
{
    public Task VegrehajtAsync(CancellationToken cancellationToken)
    {
        CaKonyvtar ca;
        try
        {
            // A singleton itt töltődik be; a TLS-ellenőrző (és minden későbbi feloldás) ugyanezt kapja.
            ca = services.GetRequiredService<CaKonyvtar>();
        }
        catch (InvalidOperationException ex)
        {
            throw new IndulasiHibaException("CA-könyvtár", ex.Message, ex);
        }

        BetoltveNaplo(ca.Gyokerek.Count, ca.Koztesek.Count, ca.KihagyottFajlok);
        return Task.CompletedTask;
    }

    [LoggerMessage(
        EventId = IndulasEsemenyek.CaKonyvtarBetoltve,
        Level = LogLevel.Information,
        Message = "A gateway CA-könyvtára betöltve: {GyokerDarab} gyökér, {KoztesDarab} köztes tanúsítvány; kihagyott fájlok: {Kihagyott}.")]
    private partial void BetoltveNaplo(int gyokerDarab, int koztesDarab, IReadOnlyList<string> kihagyott);
}

namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// Az indulási ellenőrzések (SPEC 9.4/5): az első hosted service, így a hibája a többi szolgáltatás indulása előtt
/// megállítja a hostot. A konfiguráció ellenőrzése (köztük az NFR-05) már előtte lefut (<c>ValidateOnStart</c>).
/// </summary>
internal sealed partial class IndulasiEllenorzes(IEnumerable<IIndulasiLepes> lepesek, ILogger<IndulasiEllenorzes> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        var darab = 0;
        foreach (var lepes in lepesek)
        {
            await lepes.VegrehajtAsync(cancellationToken).ConfigureAwait(false);
            darab++;
        }

        KeszNaplo(darab);
    }

    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;

    [LoggerMessage(EventId = IndulasEsemenyek.EllenorzesKesz, Level = LogLevel.Information, Message = "Az indulási ellenőrzések rendben ({LepesDarab} lépés).")]
    private partial void KeszNaplo(int lepesDarab);
}

using System.Data.Common;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Core.Szivveres;
using Iparker.Dwh.Core.Utemezes;
using Iparker.Dwh.Worker.Beallitasok;
using Microsoft.Extensions.Options;

namespace Iparker.Dwh.Worker.Szivveres;

/// <summary>
/// A szívverés (SPEC 9.4/4, NFR-31, FR-34): percenként frissíti a példány <c>WorkerAllapot</c> sorát (környezet, verzió,
/// indulás, következő napi futás, token lejárata), és rögzíti a sikeres írást a <c>/health</c>-nek. Adatbázis-hiba a
/// workert nem állítja le (0.23): a hibasorozat első elemét <c>Warning</c> jelzi, a <c>/health</c> 3 perc után nem egészséges.
/// </summary>
internal sealed partial class SzivveresSzolgaltatas(
    IWorkerAllapotRepository repository,
    SzivveresFigyelo figyelo,
    IOptions<DwhOptions> dwh,
    IOptions<UtemezesOptions> utemezes,
    TimeProvider ido,
    ILogger<SzivveresSzolgaltatas> logger) : BackgroundService
{
    private bool _hibas;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var indulas = ido.GetUtcNow();
        var kornyezet = dwh.Value.Kornyezet;
        var tokenLejarat = DwhToken.Lejarat(dwh.Value.Token);
        var napiKuldes = Utemterv.Letrehoz(utemezes.Value.NapiKuldes, utemezes.Value.Zona());
        IndultNaplo(WorkerAzonosito.Gepnev, WorkerAzonosito.Verzio, SzivveresSzabaly.Utem);

        while (!stoppingToken.IsCancellationRequested)
        {
            var most = ido.GetUtcNow();
            var jelentes = new WorkerAllapotJelentes(
                WorkerAzonosito.Gepnev, kornyezet, WorkerAzonosito.Verzio, indulas, most, napiKuldes.Kovetkezo(most), tokenLejarat);
            await IrAsync(jelentes, stoppingToken).ConfigureAwait(false);
            await Task.Delay(SzivveresSzabaly.Utem, ido, stoppingToken).ConfigureAwait(false);
        }
    }

    private async Task IrAsync(WorkerAllapotJelentes jelentes, CancellationToken stoppingToken)
    {
        try
        {
            await repository.FrissitAsync(jelentes, stoppingToken).ConfigureAwait(false);
            figyelo.Sikeres(jelentes.Szivveres);
            if (_hibas)
            {
                _hibas = false;
                HelyrealltNaplo(jelentes.Peldany);
            }
        }
        catch (Exception ex) when ((ex is DbException or TimeoutException or InvalidOperationException) && !stoppingToken.IsCancellationRequested)
        {
            // Átmeneti adatbázis-hiba (BR-60; a kapcsolatkészlet kimerülése InvalidOperationException): a következő
            // ütemben újrapróbálja. Egy hibasorozatból csak az első kerül Warning szinten a naplóba.
            if (!_hibas)
            {
                _hibas = true;
                SikertelenNaplo(ex, jelentes.Peldany, SzivveresSzabaly.Kuszob);
            }
        }
    }

    [LoggerMessage(EventId = SzivveresEsemenyek.Indult, Level = LogLevel.Information, Message = "Szívverés: példány {Peldany}, verzió {Verzio}, ütem {Utem}.")]
    private partial void IndultNaplo(string peldany, string verzio, TimeSpan utem);

    [LoggerMessage(EventId = SzivveresEsemenyek.Sikertelen, Level = LogLevel.Warning, Message = "A szívverés írása sikertelen ({Peldany}); percenként újrapróbálja. Ha {Kuszob} alatt sem sikerül, a /health nem egészséges.")]
    private partial void SikertelenNaplo(Exception ex, string peldany, TimeSpan kuszob);

    [LoggerMessage(EventId = SzivveresEsemenyek.Helyreallt, Level = LogLevel.Information, Message = "A szívverés írása újra sikeres ({Peldany}).")]
    private partial void HelyrealltNaplo(string peldany);
}

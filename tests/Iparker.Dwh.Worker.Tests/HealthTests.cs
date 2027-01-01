using System.Net;
using Iparker.Dwh.Worker.Szivveres;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A <c>/health</c> végpont és a <c>health</c> argumentum (SPEC 9.4/7, NFR-13, NFR-31, 0.23) valódi Kestrellel: csak a
/// loopback címen figyel, szívverés előtt és 3 perc után 503, friss szívverésnél 200; a próba ennek megfelelő kilépési kódot ad.
/// </summary>
public sealed class HealthTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NFR13_a_vegpont_csak_a_loopback_cimen_a_beallitott_porton_figyel()
    {
        await using var h = await Kornyezet.IndulAsync();

        var cimek = h.App.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses;

        Assert.Equal([$"http://127.0.0.1:{h.Port}"], cimek);
    }

    [Fact]
    public async Task NFR31_szivveres_elott_503()
    {
        await using var h = await Kornyezet.IndulAsync();

        using var valasz = await h.Kliens.GetAsync(h.Cim, Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, valasz.StatusCode);
        Assert.Equal("Unhealthy", await valasz.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task NFR31_friss_szivveresnel_200()
    {
        await using var h = await Kornyezet.IndulAsync();
        h.Figyelo.Sikeres(TimeProvider.System.GetUtcNow());

        using var valasz = await h.Kliens.GetAsync(h.Cim, Ct);

        Assert.Equal(HttpStatusCode.OK, valasz.StatusCode);
        Assert.Equal("Healthy", await valasz.Content.ReadAsStringAsync(Ct));
    }

    [Fact]
    public async Task NFR31_harom_percnel_regebbi_szivveresnel_503()
    {
        await using var h = await Kornyezet.IndulAsync();
        h.Figyelo.Sikeres(TimeProvider.System.GetUtcNow().AddMinutes(-4));

        using var valasz = await h.Kliens.GetAsync(h.Cim, Ct);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, valasz.StatusCode);
    }

    [Fact]
    public async Task SPEC947_a_proba_egeszseges_workernel_0_egyebkent_1()
    {
        await using var h = await Kornyezet.IndulAsync();
        var konfiguracio = Konfiguracio(h.Port);

        using var elotte = new StringWriter();
        Assert.Equal(HealthProba.NemEgeszseges, await HealthProba.FuttatAsync(konfiguracio, elotte, Ct));
        Assert.Contains("503", elotte.ToString(), StringComparison.Ordinal);

        h.Figyelo.Sikeres(TimeProvider.System.GetUtcNow());
        using var utana = new StringWriter();
        Assert.Equal(HealthProba.Egeszseges, await HealthProba.FuttatAsync(konfiguracio, utana, Ct));
        Assert.Contains("200 Healthy", utana.ToString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task SPEC947_a_proba_nem_futo_workernel_1()
    {
        using var kimenet = new StringWriter();

        Assert.Equal(HealthProba.NemEgeszseges, await HealthProba.FuttatAsync(Konfiguracio(TesztHost.SzabadPort()), kimenet, Ct));
        Assert.Contains("nem érhető el", kimenet.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(new[] { "health" }, true)]
    [InlineData(new[] { "HEALTH" }, true)]
    [InlineData(new[] { "health", "--x" }, true)]
    [InlineData(new string[0], false)]
    [InlineData(new[] { "run-once" }, false)]
    public void SPEC947_a_health_argumentum_felismerese(string[] args, bool kert) =>
        Assert.Equal(kert, HealthProba.Kert(args));

    private static IConfiguration Konfiguracio(int port) =>
        new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Health:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture) }).Build();

    private sealed class Kornyezet : IAsyncDisposable
    {
        private Kornyezet(Microsoft.AspNetCore.Builder.WebApplication app, int port)
        {
            App = app;
            Port = port;
            Cim = new Uri($"http://127.0.0.1:{port}/health");
            Figyelo = app.Services.GetRequiredService<SzivveresFigyelo>();
        }

        public Microsoft.AspNetCore.Builder.WebApplication App { get; }

        public int Port { get; }

        public Uri Cim { get; }

        public SzivveresFigyelo Figyelo { get; }

        public HttpClient Kliens { get; } = new() { Timeout = TimeSpan.FromSeconds(10) };

        public static async Task<Kornyezet> IndulAsync()
        {
            var port = TesztHost.SzabadPort();
            var app = TesztHost.EpitWeb(new Dictionary<string, string?> { ["Health:Port"] = port.ToString(System.Globalization.CultureInfo.InvariantCulture) });
            await app.StartAsync(Ct);
            return new Kornyezet(app, port);
        }

        public async ValueTask DisposeAsync()
        {
            Kliens.Dispose();
            await App.StopAsync(CancellationToken.None);
            await App.DisposeAsync();
        }
    }
}

using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Csomag;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Ertesites;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Indulas;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Levalogatas;
using Iparker.Dwh.Core.Zarolas;
using Iparker.Dwh.Infrastructure.Adatbazis;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using Iparker.Dwh.Infrastructure.Ertesites;
using Iparker.Dwh.Infrastructure.Migracio;
using Iparker.Dwh.Infrastructure.Tls;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>A host felépítése és indítása érvényes konfigurációval (SPEC 9.3, 10, NFR-42).</summary>
public sealed class HostTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NFR42_ervenyes_konfiguracioval_a_host_elindul_es_leall()
    {
        using var host = TesztHost.Epit();

        await host.StartAsync(Ct);
        await host.StopAsync(Ct);
    }

    [Theory]
    [InlineData(typeof(TimeProvider))]
    [InlineData(typeof(TimeZoneInfo))]
    [InlineData(typeof(AllapotGep))]
    [InlineData(typeof(IDbKapcsolatGyar))]
    [InlineData(typeof(ILevalogato))]
    [InlineData(typeof(IKuldesLogRepository))]
    [InlineData(typeof(IKuldesFeladatRepository))]
    [InlineData(typeof(MegszakadtFelismeres))]
    [InlineData(typeof(CaKonyvtar))]
    [InlineData(typeof(GatewayTanusitvanyEllenorzo))]
    [InlineData(typeof(IHibaNaplo))]
    [InlineData(typeof(IKuldesiZar))]
    [InlineData(typeof(SemaMigralo))]
    [InlineData(typeof(ITarGzIro))]
    [InlineData(typeof(IDeperson))]
    [InlineData(typeof(IErtesito))]
    public void A_komponensek_feloldhatok(Type tipus)
    {
        using var host = TesztHost.Epit();

        Assert.NotNull(host.Services.GetRequiredService(tipus));
    }

    [Fact]
    public void A_beallitasok_az_Infrastructure_recordjaiba_kerulnek()
    {
        using var host = TesztHost.Epit();

        var deperson = host.Services.GetRequiredService<DepersonBeallitasok>();
        Assert.Equal(new Uri("http://deperson.pelda.test:5001"), deperson.BaseUrl);
        Assert.Equal(TimeSpan.FromSeconds(120), deperson.Idokorlat);

        var ertesites = host.Services.GetRequiredService<ErtesitesBeallitasok>();
        Assert.Equal("relay.pelda.test", ertesites.Host);
        Assert.Equal(25, ertesites.Port);
        Assert.Equal(["uzem@pelda.test", "uzem2@pelda.test"], ertesites.Uzemelteto);

        Assert.Equal("Europe/Budapest", host.Services.GetRequiredService<TimeZoneInfo>().Id);
    }

    [Fact]
    public void A_Deperson_HttpClient_idokorlatja_vegtelen_a_kliens_sajat_korlatja_ervenyes()
    {
        using var host = TesztHost.Epit();

        var gyar = host.Services.GetRequiredService<IHttpClientFactory>();
        Assert.Equal(Timeout.InfiniteTimeSpan, gyar.CreateClient(nameof(IDeperson)).Timeout);
    }

    [Fact]
    public void BR65b_a_TLS_ellenorzo_a_CA_konyvtarat_az_elso_feloldaskor_tolti_be()
    {
        // Nem létező könyvtár: a host felépül (a betöltés lusta, induláskor az indulási ellenőrzés oldja fel), a feloldás okot nevez meg.
        using var host = TesztHost.Epit(new Dictionary<string, string?> { ["Dwh:Tls:CaKonyvtar"] = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N")) });

        var hiba = Assert.Throws<InvalidOperationException>(() => host.Services.GetRequiredService<GatewayTanusitvanyEllenorzo>());
        Assert.Contains("Dwh:Tls:CaKonyvtar", hiba.Message, StringComparison.Ordinal);
    }
}

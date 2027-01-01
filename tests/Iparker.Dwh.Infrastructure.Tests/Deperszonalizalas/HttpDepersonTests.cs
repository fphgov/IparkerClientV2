using System.Net;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Iparker.Dwh.Infrastructure.Tests.Deperszonalizalas;

/// <summary>
/// A Deperson REST-kliens WireMock-os fake ellen (SPEC 7.2, 15.4): siker, 500, <c>ErrorCode</c>, lassú válasz, eltérő
/// sorszám. Docker nem kell.
/// </summary>
public sealed class HttpDepersonTests : IDisposable
{
    private const string Utvonal = "/api/v1/depersonfile/FPH_szhely_20261231";
    private const string CsomagMappa = "iparker_szallas_735638_735638_20261230_20261230";
    private const string Tartalom = "fej1|fej2|nev\n1|a|Kiss Anna\n2|b|Nagy Béla";

    private static readonly DateOnly _futasNapja = new(2026, 12, 31);
    private static readonly AllomanyLeiro _szhely = AdatkorLeirok.Szallas.Allomany("szhely");

    private readonly WireMockServer _szerver = WireMockServer.Start();
    private readonly HttpClient _httpClient = new() { Timeout = Timeout.InfiniteTimeSpan };

    public void Dispose()
    {
        _httpClient.Dispose();
        _szerver.Stop();
        _szerver.Dispose();
    }

    [Fact]
    public async Task R03_sikeres_hivas_a_regi_kliens_parametereivel_es_a_valasz_az_eredmeny()
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("fej1|fej2|nev\n1|a|H1\n2|b|H2\n"));

        var eredmeny = await Kliens().DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None);

        Assert.Equal("fej1|fej2|nev\n1|a|H1\n2|b|H2", eredmeny);

        var keres = Assert.Single(_szerver.LogEntries).RequestMessage;
        Assert.NotNull(keres);
        Assert.Equal(Utvonal, keres.Path);
        Assert.Equal(_szhely.FieldMapping, Assert.Single(keres.Query!["fieldMapping"]));
        Assert.Equal(CsomagMappa, Assert.Single(keres.Query!["fileName"]));
        Assert.Equal("text/csv", Assert.Single(keres.Headers!["Accept"]));
        Assert.Equal("text/plain; charset=utf-8", Assert.Single(keres.Headers!["Content-Type"]));
        Assert.Equal(Tartalom, keres.Body);

        // UTF-8, BOM nélkül (BR-09b).
        Assert.Equal(System.Text.Encoding.UTF8.GetBytes(Tartalom), keres.BodyAsBytes);
    }

    [Fact]
    public async Task R03_a_base_url_zaro_perjele_nem_szamit()
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody(Tartalom));
        var kliens = new HttpDeperson(
            _httpClient,
            new DepersonBeallitasok(new Uri(_szerver.Url! + "/"), TimeSpan.FromSeconds(10)));

        await kliens.DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None);

        var keres = Assert.Single(_szerver.LogEntries).RequestMessage;
        Assert.NotNull(keres);
        Assert.Equal(Utvonal, keres.Path);
    }

    [Theory]
    [InlineData(500, HibaOsztaly.Atmeneti)]
    [InlineData(503, HibaOsztaly.Atmeneti)]
    [InlineData(400, HibaOsztaly.NemAtmeneti)]
    [InlineData(404, HibaOsztaly.NemAtmeneti)]
    public async Task BR53d_nem_2xx_valasz_hiba_a_statusszal(int statusz, HibaOsztaly osztaly)
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(statusz).WithBody("<html>hibaoldal: Kiss Anna</html>"));

        var hiba = await Assert.ThrowsAsync<DepersonHibaException>(
            () => Kliens().DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Equal(DepersonHibaOka.HttpStatusz, hiba.Oka);
        Assert.Equal(statusz, hiba.HttpStatusz);
        Assert.Equal(osztaly, HibaOsztalyozas.Osztalyoz(hiba.Jelleg, hiba.HttpStatusz));
        Assert.DoesNotContain("Kiss Anna", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR53d_ErrorCode_a_2xx_valaszban_hiba()
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200)
                .WithBody("{\"ErrorCode\":\"E07\",\"ErrorMessage\":\"Hibás sor: 1|a|Kiss Anna\"}"));

        var hiba = await Assert.ThrowsAsync<DepersonHibaException>(
            () => Kliens().DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Equal(DepersonHibaOka.ErrorCode, hiba.Oka);
        Assert.Equal("E07", hiba.ErrorCode);
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(hiba.Jelleg));
        Assert.DoesNotContain("Kiss Anna", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task BR53d_eltero_sorszamu_valasz_hiba()
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody("fej1|fej2|nev\n1|a|H1"));

        var hiba = await Assert.ThrowsAsync<DepersonHibaException>(
            () => Kliens().DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Equal(DepersonHibaOka.SorszamElteres, hiba.Oka);
    }

    [Fact]
    public async Task BR53d_lassu_valasz_idotullepes_es_atmeneti()
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody(Tartalom).WithDelay(TimeSpan.FromSeconds(5)));

        var hiba = await Assert.ThrowsAsync<DepersonHibaException>(
            () => Kliens(TimeSpan.FromMilliseconds(300))
                .DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Equal(DepersonHibaOka.Idotullepes, hiba.Oka);
        Assert.Equal(HibaOsztaly.Atmeneti, HibaOsztalyozas.Osztalyoz(hiba.Jelleg));
    }

    [Fact]
    public async Task A_hivo_megszakitasa_nem_idotullepes()
    {
        _szerver.Given(Request.Create().WithPath(Utvonal).UsingPost())
            .RespondWith(Response.Create().WithStatusCode(200).WithBody(Tartalom).WithDelay(TimeSpan.FromSeconds(5)));
        using var megszakitas = new CancellationTokenSource(TimeSpan.FromMilliseconds(200));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => Kliens().DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, megszakitas.Token));
    }

    [Fact]
    public async Task BR53d_elerhetetlen_szolgaltatas_halozati_hiba_es_atmeneti()
    {
        var cim = new Uri(_szerver.Url!);
        _szerver.Stop();

        var hiba = await Assert.ThrowsAsync<DepersonHibaException>(
            () => new HttpDeperson(_httpClient, new DepersonBeallitasok(cim, TimeSpan.FromSeconds(10)))
                .DeperszonalizalAsync(_szhely, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Equal(DepersonHibaOka.HalozatiHiba, hiba.Oka);
        Assert.Equal(HibaOsztaly.Atmeneti, HibaOsztalyozas.Osztalyoz(hiba.Jelleg));
    }

    [Fact]
    public async Task BR50_nem_deperszonalizalando_allomany_nem_hivja_a_Depersont()
    {
        var nemDeperszonalizalando = AdatkorLeirok.Szallas.Allomanyok.First(a => !a.Deperszonalizalando);

        await Assert.ThrowsAsync<ArgumentException>(
            () => Kliens().DeperszonalizalAsync(nemDeperszonalizalando, Tartalom, CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Empty(_szerver.LogEntries);
    }

    [Fact]
    public void A_HttpClient_Timeout_nem_lehet_kisebb_az_idokorlatnal()
    {
        using var alapKliens = new HttpClient();

        Assert.Throws<ArgumentException>(
            () => new HttpDeperson(alapKliens, new DepersonBeallitasok(new Uri("http://deperson:5001"), DepersonBeallitasok.AlapIdokorlat)));
    }

    [Theory]
    [InlineData("deperson:5001")]
    [InlineData("ftp://deperson")]
    public void A_cim_abszolut_http_cim_kell_legyen(string cim)
    {
        Assert.Throws<ArgumentException>(() => new DepersonBeallitasok(new Uri(cim, UriKind.RelativeOrAbsolute), TimeSpan.FromSeconds(1)));
    }

    [Fact]
    public void Az_idokorlat_pozitiv()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DepersonBeallitasok(new Uri("http://deperson:5001"), TimeSpan.Zero));
    }

    private HttpDeperson Kliens(TimeSpan? idokorlat = null) =>
        new(_httpClient, new DepersonBeallitasok(new Uri(_szerver.Url!), idokorlat ?? TimeSpan.FromSeconds(10)));
}

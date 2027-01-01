using System.Text;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Formazas;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Infrastructure.Deperszonalizalas;
using WireMock.RequestBuilders;
using WireMock.ResponseBuilders;
using WireMock.Server;

namespace Iparker.Dwh.Infrastructure.Tests.Deperszonalizalas;

/// <summary>
/// A valós Deperson szintetikus mintáinak (NY-26, SPEC 7.2, 0.21; <c>Mintak/README.md</c>) visszajátszása WireMockkal,
/// bájtra pontosan, a felvett státusszal és tartalomtípussal. A kliens feltevései ezeken a mintákon igazolódnak.
/// </summary>
public sealed class DepersonMintaTests : IDisposable
{
    private const string CsomagMappa = "iparker_proba_ny26_20270101";

    private static readonly DateOnly _futasNapja = new(2027, 1, 1);
    private static readonly AllomanyLeiro _szhely = AdatkorLeirok.Szallas.Allomany("szhely");
    private static readonly string _utvonal = "/api/v1/depersonfile/" + DepersonValasz.DataSourceCode(_szhely, _futasNapja);

    private readonly WireMockServer _szerver = WireMockServer.Start();
    private readonly HttpClient _httpClient = new() { Timeout = Timeout.InfiniteTimeSpan };

    public void Dispose()
    {
        _httpClient.Dispose();
        _szerver.Stop();
        _szerver.Dispose();
    }

    [Fact]
    public void NY26_a_minta_kerese_a_leiro_fejlecevel_keszult()
    {
        var keres = Szoveg("1-siker.keres.txt");

        Assert.Equal(SorFormazo.Fejlec(_szhely), keres.Split('\n')[0]);
    }

    [Fact]
    public async Task NY26_sikeres_minta_a_zaro_sorveg_nelkuli_deperszonalizalt_allomany()
    {
        var keres = Szoveg("1-siker.keres.txt");
        Valaszol(200, "text/csv", "1-siker.valasz.bin");

        var eredmeny = await Kliens().DeperszonalizalAsync(_szhely, keres, CsomagMappa, _futasNapja, CancellationToken.None);

        // A válasz egy záró \n-nel jön; a kliens levágja (BR-07), más nem változik.
        Assert.Equal(Szoveg("1-siker.valasz.bin").TrimEnd('\n'), eredmeny);
        Assert.Equal(keres.Split('\n')[0], eredmeny.Split('\n')[0]);
        Assert.Equal(keres.Split('\n').Length, eredmeny.Split('\n').Length);

        // A kérés bájtra azonos a mintáéval: a kliens ugyanazt küldi, amire a minta válaszolt.
        var naplo = Assert.Single(_szerver.LogEntries).RequestMessage;
        Assert.Equal(File.ReadAllBytes(Ut("1-siker.keres.txt")), naplo!.BodyAsBytes);
    }

    [Theory]
    [InlineData("2-csak-fejlec", "2202")]
    [InlineData("3-hiba", "2001")]
    public async Task NY26_a_hibavalasz_400_json_ErrorCode_dal_nem_atmeneti(string eset, string errorCode)
    {
        Valaszol(400, "application/json", eset + ".valasz.bin");

        var hiba = await Assert.ThrowsAsync<DepersonHibaException>(
            () => Kliens().DeperszonalizalAsync(_szhely, Szoveg(eset + ".keres.txt"), CsomagMappa, _futasNapja, CancellationToken.None));

        Assert.Equal(DepersonHibaOka.HttpStatusz, hiba.Oka);
        Assert.Equal(400, hiba.HttpStatusz);
        Assert.Equal(errorCode, hiba.ErrorCode);
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(hiba.Jelleg, hiba.HttpStatusz));

        // Az ErrorMessage a paraméter értékét is visszaírhatja: nem kerül a hibaüzenetbe (7.2).
        Assert.DoesNotContain("nincsilyeneljaras", hiba.Message, StringComparison.Ordinal);
        Assert.DoesNotContain("ErrorMessage", hiba.Message, StringComparison.Ordinal);
    }

    private static string Ut(string fajl) => Path.Combine(AppContext.BaseDirectory, "Deperszonalizalas", "Mintak", fajl);

    private static string Szoveg(string fajl) => new UTF8Encoding(false, true).GetString(File.ReadAllBytes(Ut(fajl)));

    private void Valaszol(int statusz, string tartalomTipus, string fajl) =>
        _szerver.Given(Request.Create().WithPath(_utvonal).UsingPost())
            .RespondWith(Response.Create()
                .WithStatusCode(statusz)
                .WithHeader("Content-Type", tartalomTipus)
                .WithBody(File.ReadAllBytes(Ut(fajl))));

    private HttpDeperson Kliens() =>
        new(_httpClient, new DepersonBeallitasok(new Uri(_szerver.Url!), TimeSpan.FromSeconds(10)));
}

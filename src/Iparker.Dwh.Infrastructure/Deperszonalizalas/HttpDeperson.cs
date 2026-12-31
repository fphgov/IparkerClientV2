using System.Net.Http.Headers;
using System.Text;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Deperszonalizalas;

namespace Iparker.Dwh.Infrastructure.Deperszonalizalas;

/// <summary>
/// A Deperson REST-hívása (SPEC 7.2). A paraméterek a régi kliensével azonosak (<c>dataSourceCode</c>,
/// <c>fieldMapping</c>, <c>fileName</c>, <c>Accept: text/csv</c>, <c>text/plain; charset=utf-8</c> törzs); a régitől
/// eltérően a HTTP-státuszt és a választ is ellenőrzi (BR-53d, R-03). Egy hívás, újrapróbálás nélkül.
/// </summary>
public sealed class HttpDeperson : IDeperson
{
    private const string Utvonal = "api/v1/depersonfile/";

    private static readonly Encoding _utf8BomNelkul = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);

    private readonly HttpClient _httpClient;
    private readonly DepersonBeallitasok _beallitasok;

    /// <summary>Létrehozza a klienst.</summary>
    /// <param name="httpClient">
    /// A HTTP-kliens. A <see cref="HttpClient.Timeout"/> nem lehet kisebb a beállított időkorlátnál, különben az
    /// előbb lépne életbe (az alapértelmezett 100 mp kevesebb a 7.2 szerinti 120 mp-nél).
    /// </param>
    /// <param name="beallitasok">A beállítások.</param>
    public HttpDeperson(HttpClient httpClient, DepersonBeallitasok beallitasok)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(beallitasok);
        if (httpClient.Timeout != Timeout.InfiniteTimeSpan && httpClient.Timeout < beallitasok.Idokorlat)
        {
            throw new ArgumentException(
                "A HttpClient.Timeout kisebb a Deperson időkorlátjánál; állítsd végtelenre vagy legalább az időkorlátra.",
                nameof(httpClient));
        }

        _httpClient = httpClient;
        _beallitasok = beallitasok;
    }

    public async Task<string> DeperszonalizalAsync(
        AllomanyLeiro allomany,
        string tartalom,
        string csomagMappa,
        DateOnly futasNapja,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(allomany);
        ArgumentNullException.ThrowIfNull(tartalom);
        ArgumentException.ThrowIfNullOrWhiteSpace(csomagMappa);
        if (!allomany.Deperszonalizalando)
        {
            throw new ArgumentException($"A(z) {allomany.Nev} állomány nem deperszonalizálandó (BR-50).", nameof(allomany));
        }

        using var keres = new HttpRequestMessage(HttpMethod.Post, Cim(allomany, csomagMappa, futasNapja));
        keres.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/csv"));
        keres.Content = new StringContent(tartalom, _utf8BomNelkul, "text/plain");

        using var idokorlat = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        idokorlat.CancelAfter(_beallitasok.Idokorlat);

        try
        {
            using var valasz = await _httpClient.SendAsync(keres, HttpCompletionOption.ResponseContentRead, idokorlat.Token)
                .ConfigureAwait(false);
            var szoveg = await valasz.Content.ReadAsStringAsync(idokorlat.Token).ConfigureAwait(false);

            if (!valasz.IsSuccessStatusCode)
            {
                var statusz = (int)valasz.StatusCode;
                var kod = DepersonValasz.ErrorCodeErtek(szoveg);
                throw new DepersonHibaException(
                    DepersonHibaOka.HttpStatusz,
                    allomany.Nev,
                    $"A Deperson {statusz} státusszal válaszolt a(z) {allomany.Nev} állományra (ErrorCode: {kod ?? "nincs"}).",
                    httpStatusz: statusz,
                    errorCode: kod);
            }

            return DepersonValasz.Ellenoriz(allomany.Nev, tartalom, szoveg);
        }
        catch (OperationCanceledException e) when (!cancellationToken.IsCancellationRequested)
        {
            // A saját időkorlát vagy a HttpClient.Timeout járt le, nem a hívó szakította meg.
            throw new DepersonHibaException(
                DepersonHibaOka.Idotullepes,
                allomany.Nev,
                $"A Deperson nem válaszolt {_beallitasok.Idokorlat.TotalSeconds} mp alatt a(z) {allomany.Nev} állományra.",
                innerException: e);
        }
        catch (HttpRequestException e)
        {
            throw new DepersonHibaException(
                DepersonHibaOka.HalozatiHiba,
                allomany.Nev,
                $"A Deperson nem érhető el a(z) {allomany.Nev} állományhoz ({e.HttpRequestError}).",
                innerException: e);
        }
    }

    private Uri Cim(AllomanyLeiro allomany, string csomagMappa, DateOnly futasNapja)
    {
        var alap = _beallitasok.BaseUrl.AbsoluteUri.TrimEnd('/');
        var dataSourceCode = DepersonValasz.DataSourceCode(allomany, futasNapja);
        return new Uri(
            alap + "/" + Utvonal + Uri.EscapeDataString(dataSourceCode)
            + "?fieldMapping=" + Uri.EscapeDataString(allomany.FieldMapping)
            + "&fileName=" + Uri.EscapeDataString(csomagMappa),
            UriKind.Absolute);
    }
}

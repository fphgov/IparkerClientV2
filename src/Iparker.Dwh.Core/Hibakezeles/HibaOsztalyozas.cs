namespace Iparker.Dwh.Core.Hibakezeles;

/// <summary>
/// Átmeneti és nem átmeneti hiba megkülönböztetése (BR-60, pontosítás 0.12).
/// </summary>
public static class HibaOsztalyozas
{
    private const int KeresIdotullepes = 408;
    private const int TulSokKeres = 429;

    /// <summary>
    /// A hiba osztálya. Átmeneti: időtúllépés, hálózati hiba, <c>CommunicationException</c> jellegű SOAP-hiba, HTTP 5xx,
    /// 408 és 429. Nem átmeneti: SOAP fault üzleti hibával, a többi 4xx, hitelesítési hiba és a nem besorolható hiba
    /// (ismeretlen hibára nincs újrapróbálás).
    /// </summary>
    /// <param name="jelleg">A megfigyelt hiba jellege.</param>
    /// <param name="httpStatusz">A HTTP-státuszkód; csak <see cref="HibaJelleg.HttpStatusz"/> esetén, és ott kötelező.</param>
    /// <exception cref="ArgumentException">
    /// <see cref="HibaJelleg.HttpStatusz"/> kód nélkül vagy nem hibát jelző (400–599 kívüli) kóddal, vagy más jellegnél
    /// megadott kód.
    /// </exception>
    public static HibaOsztaly Osztalyoz(HibaJelleg jelleg, int? httpStatusz = null)
    {
        if (jelleg != HibaJelleg.HttpStatusz && httpStatusz is not null)
        {
            throw new ArgumentException("HTTP-státuszkód csak HttpStatusz jellegnél adható meg.", nameof(httpStatusz));
        }

        return jelleg switch
        {
            HibaJelleg.Idotullepes or HibaJelleg.HalozatiHiba or HibaJelleg.SoapKommunikacio => HibaOsztaly.Atmeneti,
            HibaJelleg.SoapUzletiFault or HibaJelleg.Hitelesites or HibaJelleg.Egyeb => HibaOsztaly.NemAtmeneti,
            HibaJelleg.HttpStatusz => HttpOsztaly(httpStatusz),
            _ => throw new ArgumentOutOfRangeException(nameof(jelleg), jelleg, "Ismeretlen hibajelleg."),
        };
    }

    private static HibaOsztaly HttpOsztaly(int? statusz) => statusz switch
    {
        null => throw new ArgumentException("HttpStatusz jellegnél a státuszkód kötelező.", nameof(statusz)),
        (>= 500 and <= 599) or KeresIdotullepes or TulSokKeres => HibaOsztaly.Atmeneti,
        >= 400 and <= 499 => HibaOsztaly.NemAtmeneti,
        _ => throw new ArgumentException("A HTTP-státuszkód nem hibát jelez (400–599).", nameof(statusz)),
    };
}

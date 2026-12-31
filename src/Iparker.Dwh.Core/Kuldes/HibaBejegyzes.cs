namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Egy <c>ERRORS</c> sor a régi kliens formátumában (BR-64, SPEC 8.1). A küldés azonosítója valós (pozitív) vagy
/// <see langword="null"/>, soha nem 0 (R-17).
/// </summary>
public sealed record HibaBejegyzes
{
    /// <summary>Létrehoz egy bejegyzést.</summary>
    /// <param name="uzenet">A hiba rövid leírása (<c>MSGDATA</c>).</param>
    /// <param name="kivetelek">A kivétel(ek) szövege (<c>EXCEPTIONLIST</c>, kötelező).</param>
    /// <param name="verem">A veremkivonat (<c>STACKTRACE</c>).</param>
    /// <param name="kuldesLogId">A küldés, ha már van; különben <see langword="null"/>.</param>
    /// <exception cref="ArgumentOutOfRangeException">A <paramref name="kuldesLogId"/> 0 vagy negatív (R-17).</exception>
    public HibaBejegyzes(string? uzenet, string kivetelek, string? verem, int? kuldesLogId)
    {
        ArgumentNullException.ThrowIfNull(kivetelek);
        if (kuldesLogId is <= 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(kuldesLogId),
                kuldesLogId,
                "A KuldesLogId valós azonosító vagy null, soha nem 0 (R-17).");
        }

        Uzenet = uzenet;
        Kivetelek = kivetelek;
        Verem = verem;
        KuldesLogId = kuldesLogId;
    }

    /// <summary><c>MSGDATA</c>.</summary>
    public string? Uzenet { get; }

    /// <summary><c>EXCEPTIONLIST</c>.</summary>
    public string Kivetelek { get; }

    /// <summary><c>STACKTRACE</c>.</summary>
    public string? Verem { get; }

    /// <summary><c>KuldesLogId</c>: pozitív vagy <see langword="null"/> (R-17).</summary>
    public int? KuldesLogId { get; }

    /// <summary>
    /// Bejegyzés egy kivételből, ahogy a régi kliens írta: <c>EXCEPTIONLIST</c> = <see cref="Exception.ToString"/>,
    /// <c>STACKTRACE</c> = <see cref="Exception.StackTrace"/>.
    /// </summary>
    public static HibaBejegyzes Kivetelbol(string? uzenet, Exception kivetel, int? kuldesLogId)
    {
        ArgumentNullException.ThrowIfNull(kivetel);

        return new HibaBejegyzes(uzenet, kivetel.ToString(), kivetel.StackTrace, kuldesLogId);
    }
}

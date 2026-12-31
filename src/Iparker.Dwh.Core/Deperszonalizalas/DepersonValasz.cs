using System.Globalization;
using System.Text.RegularExpressions;
using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Deperszonalizalas;

/// <summary>
/// A Deperson-hívás paraméterei és a válasz ellenőrzése (SPEC 7.2, BR-53d). Tiszta függvények: a HTTP-kliens
/// (Infrastructure) csak a szállítást végzi.
/// </summary>
public static partial class DepersonValasz
{
    private const string ErrorCodeJel = "ErrorCode";

    /// <summary>
    /// A <c>dataSourceCode</c>: <c>FPH_&lt;állomány&gt;_&lt;yyyyMMdd&gt;</c>, a futás napjával, ahogy a régi kliens küldi
    /// (7.2).
    /// </summary>
    /// <param name="allomany">Az állomány leírója.</param>
    /// <param name="futasNapja">A futás napja (Europe/Budapest).</param>
    public static string DataSourceCode(AllomanyLeiro allomany, DateOnly futasNapja)
    {
        ArgumentNullException.ThrowIfNull(allomany);
        return "FPH_" + allomany.Nev + "_" + futasNapja.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
    }

    /// <summary>
    /// Igaz, ha a válasz a Deperson hibajelzését tartalmazza. A régi klienssel azonosan az <c>ErrorCode</c> szó
    /// előfordulása dönt (7.2).
    /// </summary>
    /// <param name="valasz">A válasz szövege.</param>
    public static bool HibatJelez(string valasz)
    {
        ArgumentNullException.ThrowIfNull(valasz);
        return valasz.Contains(ErrorCodeJel, StringComparison.Ordinal);
    }

    /// <summary>
    /// A válaszból kinyert <c>ErrorCode</c> érték (pl. <c>"ErrorCode":"E12"</c> → <c>E12</c>), vagy <c>null</c>, ha nem
    /// nyerhető ki. Csak rövid azonosító-karaktereket fogad el, így mezőérték nem kerülhet a naplóba (BR-52d).
    /// </summary>
    /// <param name="valasz">A válasz szövege.</param>
    public static string? ErrorCodeErtek(string valasz)
    {
        ArgumentNullException.ThrowIfNull(valasz);
        var talalat = ErrorCodeMinta().Match(valasz);
        return talalat.Success ? talalat.Groups["kod"].Value : null;
    }

    /// <summary>
    /// Ellenőrzi a 2xx válasz tartalmát, és visszaadja a deperszonalizált állományt (BR-53d). A régi klienssel azonosan
    /// a válasz elején és végén álló <c>\r</c> és <c>\n</c> levágódik (BR-07: záró sorvég nincs).
    /// </summary>
    /// <param name="allomany">Az állomány azonosítója (a hibaüzenethez).</param>
    /// <param name="keres">A Depersonnak küldött állomány.</param>
    /// <param name="valasz">A Deperson válasza.</param>
    /// <exception cref="DepersonHibaException">
    /// <c>ErrorCode</c> a válaszban, <c>\r</c> a válasz belsejében, eltérő fejlécsor vagy eltérő adatsorszám.
    /// </exception>
    public static string Ellenoriz(string allomany, string keres, string valasz)
    {
        ArgumentNullException.ThrowIfNull(allomany);
        ArgumentNullException.ThrowIfNull(keres);
        ArgumentNullException.ThrowIfNull(valasz);

        if (HibatJelez(valasz))
        {
            var kod = ErrorCodeErtek(valasz);
            throw new DepersonHibaException(
                DepersonHibaOka.ErrorCode,
                allomany,
                $"A Deperson hibát jelzett a(z) {allomany} állományra (ErrorCode: {kod ?? "nem kinyerhető"}).",
                errorCode: kod);
        }

        var tartalom = valasz.Trim('\r', '\n');

        if (tartalom.Contains('\r', StringComparison.Ordinal))
        {
            throw new DepersonHibaException(
                DepersonHibaOka.Sorveg,
                allomany,
                $"A Deperson válasza a(z) {allomany} állományra \\r sorvégjelet tartalmaz (BR-07).");
        }

        if (!ElsoSor(tartalom).SequenceEqual(ElsoSor(keres)))
        {
            throw new DepersonHibaException(
                DepersonHibaOka.FejlecElteres,
                allomany,
                $"A Deperson válaszának fejlécsora eltér a(z) {allomany} állományétól.");
        }

        var vartSorDb = AdatsorDb(keres);
        var kapottSorDb = AdatsorDb(tartalom);
        if (vartSorDb != kapottSorDb)
        {
            throw new DepersonHibaException(
                DepersonHibaOka.SorszamElteres,
                allomany,
                $"A Deperson válaszában a(z) {allomany} állomány adatsorainak száma {kapottSorDb}, a várt {vartSorDb}.");
        }

        return tartalom;
    }

    private static ReadOnlySpan<char> ElsoSor(string szoveg)
    {
        var veg = szoveg.IndexOf('\n', StringComparison.Ordinal);
        return veg < 0 ? szoveg : szoveg.AsSpan(0, veg);
    }

    // Fejléc utáni sorok száma; záró sorvég nincs (BR-07), így a sorvégek száma pontosan az adatsorok száma.
    private static int AdatsorDb(string szoveg) => szoveg.AsSpan().Count('\n');

    [GeneratedRegex("\"?ErrorCode\"?\\s*[:=]\\s*\"?(?<kod>[A-Za-z0-9_.-]{1,50})", RegexOptions.CultureInvariant, 1000)]
    private static partial Regex ErrorCodeMinta();
}

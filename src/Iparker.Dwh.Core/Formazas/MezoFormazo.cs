using System.Globalization;
using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// Egy állomány-mező szöveges alakja a leíró és a nyers DB-érték alapján (BR-08, BR-07a). IO-mentes:
/// a nyers érték az, amit az adatolvasó az oszlopra ad (<see cref="DBNull"/> vagy <c>null</c> = NULL).
/// Az első öt oszlopot (<see cref="FejreszForras"/>) a sorformázó tölti ki, nem ez az osztály.
/// </summary>
public static class MezoFormazo
{
    /// <summary>
    /// A tört számok tizedesjele: <c>,</c>. A régi kliens a <c>numeric</c> értéket a magyar Windows
    /// kultúrájával írta (<c>reader["x"].ToString()</c>); az új a régivel azonosat ír, eltérve az
    /// általános interfész-specifikáció pontjától (BR-08, döntés 2026-12-22).
    /// </summary>
    private const string TizedesJel = ",";

    private static readonly NumberFormatInfo _szamFormatum = new()
    {
        NumberDecimalSeparator = TizedesJel,
        NegativeSign = "-",
        NumberGroupSeparator = string.Empty,
    };

    /// <summary>A mező értéke a <paramref name="oszlop"/> forrása és típusa szerint.</summary>
    /// <param name="oszlop">Az oszlop leírója.</param>
    /// <param name="nyers">DB-forrásnál a nyers érték; állandó és üres forrásnál nem számít.</param>
    /// <exception cref="MezoFormazasException">A nyers érték típusa nem illik az oszlop típusához.</exception>
    public static string Formaz(OszlopLeiro oszlop, object? nyers)
    {
        ArgumentNullException.ThrowIfNull(oszlop);
        return oszlop.Forras switch
        {
            DbOszlopForras db when NullE(nyers) => db.NullErtek ?? string.Empty,
            DbOszlopForras => TipusSzerint(oszlop, nyers!),
            DbOszlopEleje eleje => Eleje(oszlop, eleje, nyers),
            AllandoForras allando => allando.Ertek,
            UresForras => string.Empty,
            FejreszForras => throw new ArgumentException(
                $"A(z) '{oszlop.Nev}' oszlop az első öt közé tartozik; a sorformázó tölti ki.", nameof(oszlop)),
            _ => throw new ArgumentException($"Ismeretlen oszlopforrás: {oszlop.Forras.GetType().Name}.", nameof(oszlop)),
        };
    }

    private static bool NullE(object? nyers) => nyers is null or DBNull;

    private static string TipusSzerint(OszlopLeiro oszlop, object nyers) => (oszlop.Tipus, nyers) switch
    {
        // Szöveg: trim és tisztítás (BR-08, BR-07a); az Ido (HH24:MM) a DB-ben szöveg.
        (DwhTipus.Karakteres or DwhTipus.Ido or DwhTipus.Azonosito, string s) => Szoveg(s),

        // Szám és azonosító: a futtató kultúrától függetlenül, a decimal skálájával (120,00), mint a régi ToString().
        (DwhTipus.Azonosito or DwhTipus.Numerikus or DwhTipus.Karakteres, _) when Szam(nyers) is { } szam => szam,

        // Dátum: yyyy-MM-dd; az 1400 előtti dátumot a DWH cseréli, mi változatlanul küldjük (BR-08).
        (DwhTipus.Datum, DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        (DwhTipus.Datum, DateOnly d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),

        // Évszám: a DB-ben int (forg.ev, ntakellenorzes.eloiras_ev), kimenet yyyy (R-24).
        (DwhTipus.Ev, int ev) when ev is >= 1 and <= 9999 => ev.ToString("D4", CultureInfo.InvariantCulture),
        (DwhTipus.Ev, short ev) when ev is >= 1 and <= 9999 => ev.ToString("D4", CultureInfo.InvariantCulture),
        (DwhTipus.Ev, DateTime d) => d.ToString("yyyy", CultureInfo.InvariantCulture),
        (DwhTipus.Ev, DateOnly d) => d.ToString("yyyy", CultureInfo.InvariantCulture),

        // Logikai: 1 / 0 (BR-08).
        (DwhTipus.Logikai, bool b) => b ? "1" : "0",

        _ => throw new MezoFormazasException(
            $"A(z) '{oszlop.Nev}' oszlop ({oszlop.Tipus}) nem formázható {nyers.GetType().Name} értékből."),
    };

    private static string? Szam(object nyers) => nyers switch
    {
        byte n => n.ToString(_szamFormatum),
        short n => n.ToString(_szamFormatum),
        int n => n.ToString(_szamFormatum),
        long n => n.ToString(_szamFormatum),
        decimal n => n.ToString(_szamFormatum),
        _ => null,
    };

    private static string Szoveg(string s) => MezoTisztito.Tisztit(s.Trim());

    private static string Eleje(OszlopLeiro oszlop, DbOszlopEleje eleje, object? nyers)
    {
        if (NullE(nyers))
        {
            return string.Empty;
        }

        if (nyers is not string s)
        {
            throw new MezoFormazasException(
                $"A(z) '{oszlop.Nev}' oszlop szöveges forrást vár, {nyers!.GetType().Name} érkezett.");
        }

        // A rövidebb érték teljes egészében megy; a hossz ellenőrzése az előellenőrzésé (FR-07).
        var szoveg = Szoveg(s);
        return szoveg.Length <= eleje.Hossz ? szoveg : szoveg[..eleje.Hossz];
    }
}

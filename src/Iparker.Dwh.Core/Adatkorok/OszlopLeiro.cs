namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>Egy állomány egy oszlopa (BR-01, D-10).</summary>
/// <param name="Nev">A DWH-beli oszlopnév (fejléc).</param>
/// <param name="Tipus">DWH-adattípus (15.2, BR-08).</param>
/// <param name="Forras">Az érték forrása.</param>
/// <param name="ElsodlegesKulcs">Az üzleti specifikáció szerinti elsődleges kulcs része (FR-07, BR-08a).</param>
/// <param name="DeperszonEljaras">Deperszonalizációs eljárás neve, ha a mezőt deperszonalizálni kell (BR-04).</param>
public sealed record OszlopLeiro(
    string Nev,
    DwhTipus Tipus,
    OszlopForras Forras,
    bool ElsodlegesKulcs = false,
    string? DeperszonEljaras = null)
{
    /// <summary>A forrástábla egy oszlopa.</summary>
    public static OszlopLeiro Db(
        string nev,
        DwhTipus tipus,
        string dbOszlop,
        bool pk = false,
        string? deperszon = null,
        string? nullErtek = null) =>
        new(nev, tipus, new DbOszlopForras(dbOszlop, nullErtek), pk, deperszon);

    /// <summary>A forrástábla egy szöveges oszlopának eleje.</summary>
    public static OszlopLeiro Eleje(string nev, DwhTipus tipus, string dbOszlop, int hossz, string? deperszon = null) =>
        new(nev, tipus, new DbOszlopEleje(dbOszlop, hossz), DeperszonEljaras: deperszon);

    /// <summary>
    /// Mindig üres oszlop. Eljárásnévvel akkor, ha a fieldMappingben a spec szerint szerepelnie kell
    /// (a Deperson üres mezőn nem változtat; BR-04, R-24).
    /// </summary>
    public static OszlopLeiro Ures(string nev, DwhTipus tipus, string? deperszon = null) =>
        new(nev, tipus, UresForras.Ertek, DeperszonEljaras: deperszon);

    /// <summary>Mindig azonos értékű oszlop.</summary>
    public static OszlopLeiro Allando(string nev, DwhTipus tipus, string ertek) => new(nev, tipus, new AllandoForras(ertek));
}

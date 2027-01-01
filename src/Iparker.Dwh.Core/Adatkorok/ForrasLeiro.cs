namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// Egy állomány forrása: tábla, delta-oszlop és további sorszűrő feltételek. A SQL-t ebből az
/// Infrastructure generálja (BR-01, BR-10a); itt csak deklaráció van.
/// </summary>
/// <param name="Tabla">A forrástábla.</param>
/// <param name="Feltetelek">További sorszűrő feltételek (a delta-szűrésen felül).</param>
/// <param name="DeltaOszlop">A változás időpontja; a delta-szűrés és a rendezés alapja (BR-10a, BR-08a).</param>
public sealed record ForrasLeiro(string Tabla, IReadOnlyList<SorFeltetel> Feltetelek, string DeltaOszlop = ForrasLeiro.UtolsoModDatuma)
{
    public const string UtolsoModDatuma = nameof(UtolsoModDatuma);

    public ForrasLeiro(string tabla)
        : this(tabla, [])
    {
    }
}

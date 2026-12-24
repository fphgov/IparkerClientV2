namespace Iparker.Dwh.Core.Eloellenorzes;

/// <summary>
/// A DWH formai ellenőrzésének hibakódjai, amelyeket a feladó oldali előellenőrzés is ad (FR-07, ASP2 DWH
/// hibakód-katalógus v4.1, <c>dat_ellenorzes.sh</c>, <c>dat_lista.sh</c>).
/// </summary>
public static class DwhHibakod
{
    /// <summary>A napló nem létezik a csomagban.</summary>
    public const int NincsNaplo = 16;

    /// <summary>A csomagban lévő <c>.dat</c> állományok száma nem egyezik a naplóban jelzettel.</summary>
    public const int AllomanySzam = 17;

    /// <summary>Az állomány sorainak száma eltér a naplóban jelzettől.</summary>
    public const int NaploSorszam = 18;

    /// <summary>A naplóban szereplő állomány nem található a csomagban.</summary>
    public const int HianyzoAllomany = 19;

    /// <summary>Az állomány nem megfelelő oszlopszerkezetű (fejléc, mezőszám).</summary>
    public const int Oszlopszerkezet = 20;

    /// <summary>Az állomány rossz sorvégjelet tartalmaz.</summary>
    public const int Sorvegjel = 28;

    /// <summary>Az állományban nem teljesül az elsődleges kulcs egyedisége.</summary>
    public const int Egyediseg = 29;

    /// <summary>A napló formátuma nem megfelelő.</summary>
    public const int NaploFormatum = 41;

    /// <summary>Az állomány (vagy a csomag) neve nem felel meg az előírásoknak.</summary>
    public const int Nev = 51;

    /// <summary>Az állományban hibás időszakra vonatkozó adatok vannak.</summary>
    public const int Idoszak = 53;

    /// <summary>Az állomány rossz karakterkódolással készült (nem UTF-8, vagy BOM-mal).</summary>
    public const int Karakterkodolas = 54;

    /// <summary>Null érték kulcsmezőben.</summary>
    public const int UresKulcsmezo = 58;

    /// <summary>Az azonosító mezők vagy az állomány nevében a PIR nem a metaadatoknak megfelelő.</summary>
    public const int Azonositok = 59;

    /// <summary>A kód rövid leírása a katalógus szerint (a hibaüzenethez, FR-07).</summary>
    public static string Leiras(int kod) => kod switch
    {
        NincsNaplo => "a napló nem létezik",
        AllomanySzam => "a .dat állományok száma eltér a naplótól",
        NaploSorszam => "a sorok száma eltér a naplóban jelzettől",
        HianyzoAllomany => "a naplóban szereplő állomány nincs a csomagban",
        Oszlopszerkezet => "nem megfelelő oszlopszerkezet",
        Sorvegjel => "rossz sorvégjel",
        Egyediseg => "nem teljesül az egyediség",
        NaploFormatum => "a napló formátuma nem megfelelő",
        Nev => "a név nem felel meg az előírásoknak",
        Idoszak => "hibás időszakra vonatkozó adatok",
        Karakterkodolas => "rossz karakterkódolás",
        UresKulcsmezo => "null érték kulcsmezőben",
        Azonositok => "az azonosító mezők nem a metaadatoknak megfelelők",
        _ => throw new ArgumentOutOfRangeException(nameof(kod), kod, "Nem előellenőrzési hibakód."),
    };
}

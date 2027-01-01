namespace Iparker.Dwh.Core.Eloellenorzes;

/// <summary>
/// A DWH hibakód-katalógus (v4.1) kódjai, amelyekre a kód hivatkozik: a formai ellenőrzés kódjai, amelyeket a feladó
/// oldali előellenőrzés is ad (FR-07, <c>dat_ellenorzes.sh</c>, <c>dat_lista.sh</c>), és az újrakezdési pont
/// leképezésének további kódjai (BR-64a). A 203 és a 210 a <see cref="Allapot.FolyamatStatusz"/>-ban van.
/// </summary>
public static class DwhHibakod
{
    /// <summary>A tar.gz nem csomagolható ki: sérült vagy nem jó formátumú (<c>targz_ellenorzes</c>).</summary>
    public const int NemKibonthato = 13;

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

    /// <summary>A csomag checksumja nem a lánc szerinti (<c>checksum_vizsgalat.sh</c>, BR-30).</summary>
    public const int Checksum = 22;

    /// <summary>Az állomány rossz sorvégjelet tartalmaz.</summary>
    public const int Sorvegjel = 28;

    /// <summary>Az állományban nem teljesül az elsődleges kulcs egyedisége.</summary>
    public const int Egyediseg = 29;

    /// <summary>A vírusellenőrzés nem futott le (<c>virus_ellenorzes.sh</c>).</summary>
    public const int VirusEllenorzesHiba = 31;

    /// <summary>Az állomány lehetséges, hogy vírusfertőzött (<c>virus_ellenorzes.sh</c>).</summary>
    public const int Virus = 32;

    /// <summary>Az állomány oszlopai nem megfelelő formátumúak (<c>formatum_ellenorzes.sh</c>).</summary>
    public const int OszlopFormatum = 33;

    /// <summary>
    /// A tar.gz kicsomagolása sikertelen (<c>csomag_kibontas.sh</c>). A <c>dat_ellenorzes.sh</c> technikai hibaként is
    /// használja (egyediség-ellenőrzés oszlopneve); az újrakezdési pontnál a felhasználói jelentés dönt (BR-64a).
    /// </summary>
    public const int Kicsomagolas = 34;

    /// <summary>A napló formátuma nem megfelelő.</summary>
    public const int NaploFormatum = 41;

    /// <summary>Az állomány (vagy a csomag) neve nem felel meg az előírásoknak.</summary>
    public const int Nev = 51;

    /// <summary>Űrlapcsomagnál az időszak kezdete nem az év első napja (IPARKER-nél nem fordul elő).</summary>
    public const int UrlapIdoszakKezdete = 52;

    /// <summary>Az állományban hibás időszakra vonatkozó adatok vannak.</summary>
    public const int Idoszak = 53;

    /// <summary>Az állomány rossz karakterkódolással készült (nem UTF-8, vagy BOM-mal).</summary>
    public const int Karakterkodolas = 54;

    /// <summary>Null érték kulcsmezőben.</summary>
    public const int UresKulcsmezo = 58;

    /// <summary>Az azonosító mezők vagy az állomány nevében a PIR nem a metaadatoknak megfelelő.</summary>
    public const int Azonositok = 59;

    /// <summary>
    /// Űrlapcsomagnál a <c>pir_azon</c> mező hibás (DWH 60; IPARKER-nél nem fordul elő). A helyi 60-as állapot más
    /// (BR-50a, <see cref="Allapot.FolyamatStatusz.SikertelenFeltoltes"/>).
    /// </summary>
    public const int UrlapPirAzon = 60;

    /// <summary>A csomag nem a megfelelő verziójú Deperson programmal készült (<c>targz_ellenorzes</c>).</summary>
    public const int DepersonVerzio = 61;

    /// <summary>Teszt prefixű csomagot az adattárház már nem fogad (SSIS).</summary>
    public const int TesztPrefix = 200;

    /// <summary>A legelső csomag csak ősfeltöltés lehet (SSIS).</summary>
    public const int ElsoCsakOsfeltoltes = 201;

    /// <summary>Csak az első csomag lehet ősfeltöltés (SSIS).</summary>
    public const int OsfeltoltesCsakElso = 202;

    /// <summary>Az időszak kezdete csak az év első napja lehet (SSIS, űrlap).</summary>
    public const int IdoszakEvElso = 204;

    /// <summary>Az időszak vége csak péntek lehet (SSIS, űrlap).</summary>
    public const int IdoszakPentek = 205;

    /// <summary>Az időszak vége csak hónap vége lehet (SSIS, űrlap).</summary>
    public const int IdoszakHoVege = 206;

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

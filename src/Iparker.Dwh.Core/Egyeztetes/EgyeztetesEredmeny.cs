namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>Az automatikus egyeztetés kimenete (FR-08, BR-59).</summary>
public enum EgyeztetesKimenet
{
    /// <summary>A lánc javítva: az igazolt küldés 50, a rá épülő elutasítottak 902 (BR-59).</summary>
    Javitva,

    /// <summary>A kliens utolsó sikeres küldése is a DWH szerinti intervallum: a 203 más okból jött (BR-59).</summary>
    NincsTeendo,

    /// <summary>Automatikus javítás nincs, a lánc blokkolt, admin döntés kell (BR-59, BR-59b, FR-15).</summary>
    Blokkolt,

    /// <summary>A 203-as küldés hibanaplójából az intervallum nem olvasható ki (BR-58/3).</summary>
    NincsIntervallum,
}

/// <summary>Egy automatikus egyeztetés eredménye, a naplózáshoz és a feladat lezárásához.</summary>
/// <param name="KuldesLogId">Az elutasított küldés, amelynek hibanaplója az egyeztetést kiváltotta.</param>
/// <param name="AdatkorKod">Az adatkör kódja (a naplóhoz).</param>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="Intervallum">A DWH szerinti utolsó sikeres intervallum, ha kiolvasható volt.</param>
/// <param name="Dontes">A döntés, ha volt intervallum.</param>
/// <param name="Uzenet">Rövid, személyes adatot nem tartalmazó leírás.</param>
public sealed record EgyeztetesEredmeny(
    int KuldesLogId,
    string AdatkorKod,
    EgyeztetesKimenet Kimenet,
    DwhIntervallum? Intervallum,
    EgyeztetesDontes? Dontes,
    string Uzenet)
{
    /// <summary>A blokkolás oka, ha blokkolt.</summary>
    public BlokkolasOka? Ok => (Dontes as EgyeztetesDontes.Blokkolt)?.Ok;
}

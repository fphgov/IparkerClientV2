using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>A kézi lánc-igazítás (FR-21, BR-59d) kimenete.</summary>
public enum LancIgazitasKimenet
{
    /// <summary>Előnézet: a lánc javítható, a javaslat és az ujjlenyomat az eredményben; semmi nem változott.</summary>
    Elonezet,

    /// <summary>Előnézet: a lánc így nem javítható (blokkolt, nincs teendő); semmi nem változott.</summary>
    NemJavithato,

    /// <summary>Végrehajtás: a váltások, az <c>UzenetAzonosito</c> és az <c>ERRORS</c> bejegyzés kiírva.</summary>
    Vegrehajtva,

    /// <summary>
    /// Végrehajtás: a hivatkozott előnézet nem megfelelő (nincs, nem lánc-igazítás előnézete, nem kész, más adatkör vagy
    /// paraméter, nincs ujjlenyomat); semmi nem változott.
    /// </summary>
    ErvenytelenElonezet,

    /// <summary>Végrehajtás: a <c>KuldesLog</c> az előnézet óta megváltozott, új előnézet kell; semmi nem változott.</summary>
    ElavultElonezet,
}

/// <summary>A kézi lánc-igazítás (FR-21, BR-59d) eredménye.</summary>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="AdatkorId">Az adatkör.</param>
/// <param name="Uzenet">A feladat eredményüzenete; előnézetnél az utolsó sora az ujjlenyomat. Személyes adat nincs benne.</param>
/// <param name="ElonezetFeladatId">Végrehajtásnál a hivatkozott előnézet feladata.</param>
/// <param name="IgazoltKuldesLogId">A DWH által igazolt küldés, ha a lánc javítható.</param>
/// <param name="Ok">Nem javítható előnézetnél a blokkolás oka; <see langword="null"/>, ha nincs teendő.</param>
public sealed record LancIgazitasEredmeny(
    LancIgazitasKimenet Kimenet,
    int AdatkorId,
    string Uzenet,
    int? ElonezetFeladatId = null,
    int? IgazoltKuldesLogId = null,
    BlokkolasOka? Ok = null)
{
    /// <summary>Az adatkör kódja (naplózáshoz); ismeretlen azonosítónál a szám.</summary>
    public string AdatkorKod => Statusz.StatuszLekerdezesEredmeny.Kod(AdatkorId);

    /// <summary>
    /// A feladat lezárása: az előnézet és a végrehajtás kész, a többi hibás (0.29: a nem javítható előnézetre végrehajtás
    /// nem hivatkozhat).
    /// </summary>
    public FeladatLezaras Lezaras() => Kimenet is LancIgazitasKimenet.Elonezet or LancIgazitasKimenet.Vegrehajtva
        ? FeladatLezaras.Kesz(Uzenet, IgazoltKuldesLogId)
        : FeladatLezaras.Hibas(Uzenet, IgazoltKuldesLogId);
}

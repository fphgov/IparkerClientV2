using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>Egy dry-run kimenete (FR-12, SPEC 0.28).</summary>
public enum DryRunKimenet
{
    /// <summary>A csomag elkészült, az előellenőrzés rendben, a csomagtárban letölthető.</summary>
    Kesz,

    /// <summary>Üres csomag (BR-21): tar.gz és letölthető állomány nincs.</summary>
    Ures,

    /// <summary>Az előellenőrzés hibát talált (FR-07); a csomag ennek ellenére a csomagtárba került.</summary>
    EloellenorzesHiba,

    /// <summary>A csomag előkészítése hibával leállt (pl. Deperson-hiba); csomag nincs.</summary>
    Sikertelen,
}

/// <summary>Egy dry-run eredménye, a naplózáshoz és a feladat lezárásához. Küldés nem jön létre.</summary>
/// <param name="AdatkorKod">Az adatkör kódja.</param>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="Uzenet">Rövid, személyes adatot nem tartalmazó leírás (a feladat eredményébe kerül).</param>
/// <param name="Csomagnev">A csomagnév, ahogy élesben menne (BR-05, BR-14).</param>
/// <param name="Ures">Üres csomag volt-e (BR-21).</param>
/// <param name="Meret">A tar.gz mérete bájtban, ha készült.</param>
/// <param name="Kivetel">A kimenetet okozó kivétel, a naplózáshoz.</param>
public sealed record DryRunEredmeny(
    string AdatkorKod,
    DryRunKimenet Kimenet,
    string Uzenet,
    string Csomagnev,
    bool Ures = false,
    int? Meret = null,
    Exception? Kivetel = null)
{
    /// <summary>A feladat lezárása: kész, ha a csomag elkészült vagy üres; hibás előellenőrzésnél és hibánál hibás.</summary>
    public FeladatLezaras Lezaras => Kimenet is DryRunKimenet.Kesz or DryRunKimenet.Ures
        ? FeladatLezaras.Kesz(AdatkorKod + ": " + Uzenet)
        : FeladatLezaras.Hibas(AdatkorKod + ": " + Uzenet);
}

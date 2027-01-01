using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Statusz;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>Egy adatkör küldésének kimenete (SPEC 9.4/3).</summary>
public enum AdatkorKuldesKimenet
{
    /// <summary>A lánc naprakész, nincs teendő (BR-10).</summary>
    Naprakesz,

    /// <summary>Függő (1, 2, 3, 0) küldés miatt kihagyva (BR-51, FR-05); a státuszt az esti lekérdezés kezeli.</summary>
    FuggoMiattKihagyva,

    /// <summary>A lánc beavatkozásra vagy egyeztetésre vár (BR-13, BR-55, BR-57); küldés nem indult.</summary>
    Blokkolt,

    /// <summary>A DWH átvette (3).</summary>
    Feltoltve,

    /// <summary>A küldés 60-as állapotba került (BR-53d, FR-07, BR-60a, BR-61).</summary>
    Sikertelen,

    /// <summary>A feltöltés kimenetele bizonytalan (903, BR-57).</summary>
    Bizonytalan,

    /// <summary>A feltöltés váratlan hibával megszakadt (901, BR-55).</summary>
    Megszakadt,

    /// <summary>
    /// „A csomag már létezik.” válasz nélküli kísérlet után: a csomag valószínűleg megérkezett, állapota nem kérdezhető
    /// (901, BR-60b); admin döntés kell.
    /// </summary>
    MarLetezik,

    /// <summary>„A csomag már létezik.” az első válaszra: a BR-14 sérült, programhiba (60, BR-60b).</summary>
    CsomagnevUtkozes,
}

/// <summary>Egy adatkör küldésének eredménye, a naplózáshoz és a feladat lezárásához.</summary>
/// <param name="AdatkorKod">Az adatkör kódja.</param>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="Uzenet">Rövid, személyes adatot nem tartalmazó leírás (a feladat eredményébe kerül).</param>
/// <param name="KuldesLogId">A létrejött küldés, ha indult.</param>
/// <param name="Csomagnev">A csomagnév, ha indult küldés.</param>
/// <param name="Ures">Üres csomag volt-e (BR-21).</param>
/// <param name="FeladasAzonosito">A küldés <c>FeladasAzonosito</c>-ja, ha indult.</param>
/// <param name="DocumentId">A DWH <c>documentId</c>-ja, ha átvette.</param>
/// <param name="Okok">A blokkolás vagy a kihagyás okai.</param>
/// <param name="Kivetel">A kimenetet okozó kivétel, a naplózáshoz.</param>
/// <param name="Statuszok">A küldés előtti státuszlekérdezések (BR-51), ha voltak.</param>
public sealed record AdatkorKuldesEredmeny(
    string AdatkorKod,
    AdatkorKuldesKimenet Kimenet,
    string Uzenet,
    int? KuldesLogId = null,
    string? Csomagnev = null,
    bool Ures = false,
    Guid? FeladasAzonosito = null,
    string? DocumentId = null,
    IReadOnlyList<FeladatHibaOka>? Okok = null,
    Exception? Kivetel = null,
    IReadOnlyList<StatuszLekerdezesEredmeny>? Statuszok = null)
{
    /// <summary>Rendben zárult-e: nincs teendő, kihagyva (várt eset) vagy feltöltve.</summary>
    public bool Rendben => Kimenet is AdatkorKuldesKimenet.Naprakesz or AdatkorKuldesKimenet.FuggoMiattKihagyva or AdatkorKuldesKimenet.Feltoltve;

    /// <summary>
    /// A feladat lezárása az adatkörök eredményéből: kész, ha mind rendben van, egyébként hibás; a küldés azonosítója,
    /// ha pontosan egy küldés indult.
    /// </summary>
    /// <param name="eredmenyek">Az adatkörök eredményei, legalább egy.</param>
    public static FeladatLezaras Lezaras(IReadOnlyList<AdatkorKuldesEredmeny> eredmenyek)
    {
        ArgumentNullException.ThrowIfNull(eredmenyek);
        ArgumentOutOfRangeException.ThrowIfZero(eredmenyek.Count);

        var uzenet = string.Join("; ", eredmenyek.Select(e => e.AdatkorKod + ": " + e.Uzenet));
        var kuldesek = eredmenyek.Where(e => e.KuldesLogId is not null).ToList();
        var kuldesLogId = kuldesek.Count == 1 ? kuldesek[0].KuldesLogId : null;
        return eredmenyek.All(e => e.Rendben)
            ? FeladatLezaras.Kesz(uzenet, kuldesLogId)
            : FeladatLezaras.Hibas(uzenet, kuldesLogId);
    }
}

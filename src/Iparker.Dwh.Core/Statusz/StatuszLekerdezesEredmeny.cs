using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Statusz;

/// <summary>Egy függő küldés státuszlekérdezésének kimenete (FR-03, BR-51, BR-62).</summary>
public enum StatuszLekerdezesKimenet
{
    /// <summary>A DWH sikeresnek jelezte (50 vagy 6, BR-54).</summary>
    Lezarult,

    /// <summary>A DWH hibát jelzett (DWH hibakód, 60 vagy 999); a hibanaplót a worker letöltötte (FR-04), ha volt.</summary>
    DwhHiba,

    /// <summary>A küldés továbbra is függő (3 vagy 0); az esti lekérdezés után értesítés jár (FR-46).</summary>
    Fuggo,

    /// <summary>A lekérdezés az újrapróbálás után sem sikerült (BR-62); az állapot nem változott.</summary>
    NemSikerult,

    /// <summary>A küldésnek nincs DWH <c>documentId</c>-ja, a státusz nem kérdezhető le.</summary>
    NincsDokumentumAzonosito,
}

/// <summary>A hibanapló letöltésének kimenete (FR-04, BR-60c).</summary>
public enum HibanaploKimenet
{
    /// <summary>Nem kellett: a státusz nem hibás.</summary>
    NemKellett,

    /// <summary>Letöltve, a <c>DwhHibanaplo</c>-ba és az <c>ERRORS</c>-ba mentve.</summary>
    Mentve,

    /// <summary>„Nem tartozik hiba log …”: a DWH-nál nincs hibanapló (BR-60c).</summary>
    NincsNaplo,

    /// <summary>A letöltés az újrapróbálás után sem sikerült.</summary>
    NemSikerult,
}

/// <summary>Egy függő küldés státuszlekérdezésének eredménye, a naplózáshoz és a feladat lezárásához.</summary>
/// <param name="KuldesLogId">A küldés.</param>
/// <param name="AdatkorKod">Az adatkör kódja (a naplóhoz).</param>
/// <param name="DocumentId">A DWH <c>documentId</c>-ja.</param>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="RegiStatusz">Az állapot a lekérdezés előtt.</param>
/// <param name="UjStatusz">Az állapot a lekérdezés után.</param>
/// <param name="Uzenet">Rövid, személyes adatot nem tartalmazó leírás.</param>
/// <param name="Hibanaplo">A hibanapló letöltésének kimenete.</param>
/// <param name="Egyeztetes">Az automatikus egyeztetés eredménye, ha a hibanapló alapján lefutott (FR-08, BR-58/3).</param>
public sealed record StatuszLekerdezesEredmeny(
    int KuldesLogId,
    string AdatkorKod,
    string? DocumentId,
    StatuszLekerdezesKimenet Kimenet,
    int RegiStatusz,
    int UjStatusz,
    string Uzenet,
    HibanaploKimenet Hibanaplo = HibanaploKimenet.NemKellett,
    EgyeztetesEredmeny? Egyeztetes = null)
{
    /// <summary>Az esti lekérdezés feladatának üzenete, ha nincs függő küldés.</summary>
    public const string NincsFuggoUzenet = "Nincs függő (3, 0) küldés, nincs teendő (FR-03).";

    /// <summary>
    /// Rendben zárult-e a lekérdezés: a DWH válaszolt, és ha kellett, a hibanapló letöltése is sikerült (vagy nincs napló,
    /// BR-60c). A DWH által jelzett hiba és a még függő küldés várt kimenet.
    /// </summary>
    public bool Rendben =>
        Kimenet is StatuszLekerdezesKimenet.Lezarult or StatuszLekerdezesKimenet.DwhHiba or StatuszLekerdezesKimenet.Fuggo
        && Hibanaplo != HibanaploKimenet.NemSikerult;

    /// <summary>
    /// A státuszlekérdezés feladatának lezárása: kész, ha minden lekérdezés rendben volt (függő küldés nélkül is),
    /// egyébként hibás; a küldés azonosítója, ha pontosan egy küldést érintett.
    /// </summary>
    /// <param name="eredmenyek">A lekérdezések eredményei.</param>
    public static FeladatLezaras Lezaras(IReadOnlyList<StatuszLekerdezesEredmeny> eredmenyek)
    {
        ArgumentNullException.ThrowIfNull(eredmenyek);
        if (eredmenyek.Count == 0)
        {
            return FeladatLezaras.Kesz(NincsFuggoUzenet);
        }

        var uzenet = string.Join("; ", eredmenyek.Select(e => $"{e.AdatkorKod} KuldesLog {e.KuldesLogId}: {e.Uzenet}"));
        var kuldesLogId = eredmenyek.Count == 1 ? eredmenyek[0].KuldesLogId : (int?)null;
        return eredmenyek.All(e => e.Rendben)
            ? FeladatLezaras.Kesz(uzenet, kuldesLogId)
            : FeladatLezaras.Hibas(uzenet, kuldesLogId);
    }

    /// <summary>Az adatkör kódja az azonosítóból; ismeretlen (régi) azonosítónál a szám.</summary>
    internal static string Kod(int adatkorId) =>
        AdatkorLeirok.Osszes.FirstOrDefault(a => a.AdatkorId == adatkorId)?.Kod
        ?? adatkorId.ToString(System.Globalization.CultureInfo.InvariantCulture);
}

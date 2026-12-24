using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Allapot;

/// <summary>
/// A küldési állapotgép (SPEC 6.9, BR-52, BR-53). Minden állapotváltás ezen megy át: a komponens eldönti, hogy a
/// váltás megengedett-e, és előállítja a <c>KuldesLogEsemeny</c> tartalmát. Az átmenet kulcsa
/// (régi állapot, új állapot, forrás).
/// </summary>
/// <remarks>
/// Az átmenetek a 6.9 ábrája (SPEC 0.8: a BR-55, a BR-59, a BR-59d és a BR-60b átmeneteivel
/// együtt). Azonos régi és új állapot nem váltás: nincs esemény (pl. a státuszlekérdezés ismét 0-t ad).
/// </remarks>
/// <param name="ido">Az esemény időpontjának forrása (NFR-20).</param>
public sealed class AllapotGep(TimeProvider ido)
{
    private readonly TimeProvider _ido = ido ?? throw new ArgumentNullException(nameof(ido));

    /// <summary>
    /// Megengedett-e a váltás (BR-53). Azonos régi és új állapotra <see langword="false"/>: az nem váltás.
    /// </summary>
    public static bool Megengedett(int? regi, int uj, ValtasForrasa forras) => forras switch
    {
        // Új küldés, előkészítés, feltöltés (6.9 ábra). 2 → 901: „A csomag már létezik.” újrapróbálásnál, ha az
        // állapot nem kérdezhető le (BR-60b).
        ValtasForrasa.Kuldes => (regi, uj) switch
        {
            (null, Csomagelokeszites) => true,
            (Csomagelokeszites, KuldesInditasa or SikertelenFeltoltes) => true,
            (KuldesInditasa, Feltoltve or SikertelenFeltoltes or Bizonytalan or Megszakadt) => true,
            _ => false,
        },

        // BR-55: 1 vagy 2 állapotú küldés futó feladat nélkül.
        ValtasForrasa.MegszakadtFelismeres => regi is Csomagelokeszites or KuldesInditasa && uj == Megszakadt,

        // A DWH-státusz feldolgozása (6.9 ábra; a 6-os átminősítés a BR-63 szerint már a hívó dolga).
        ValtasForrasa.StatuszLekerdezes => regi switch
        {
            Feltoltve => uj is Feldolgozas or Sikeres or Figyelmeztetes || DwhHibasE(uj),
            Feldolgozas => uj is Sikeres or Figyelmeztetes || DwhHibasE(uj),
            _ => false,
        },

        // 903 → 3 / 50 / 902 (6.9 ábra); 901 → 3, ha a DWH a csomagnév alapján ismeri, a további lépés
        // státuszlekérdezés (BR-55); 60 / 901 → 50, a DWH által igazolt küldés, és 203 / 210 → 902, a rá épülő,
        // 203-mal elutasított küldés (BR-59).
        ValtasForrasa.Egyeztetes => (regi, uj) switch
        {
            (Bizonytalan, Feltoltve or Sikeres or Elvetve) => true,
            (Megszakadt, Feltoltve or Sikeres) => true,
            (SikertelenFeltoltes, Sikeres) => true,
            (HibasIdoIntervallum or CsomagHibas, Elvetve) => true,
            _ => false,
        },

        // BR-59d: lezárt, nem sikeres vagy egyeztetésre váró küldés → 50 vagy 902; futó, függő (1, 2, 3, 0) nem.
        ValtasForrasa.LancIgazitas => regi is { } r && LezartNemSikeresE(r) && uj is Sikeres or Elvetve,

        // FR-15: a megszakadt küldés kézi lezárása.
        ValtasForrasa.AdminLezaras => regi == Megszakadt && uj == Elvetve,

        _ => false,
    } && regi != uj;

    /// <summary>
    /// Állapotváltás (BR-52, BR-53).
    /// </summary>
    /// <returns>Az esemény adatai; <see langword="null"/>, ha a régi és az új állapot azonos (nincs váltás).</returns>
    /// <exception cref="ArgumentOutOfRangeException">A régi vagy az új kód nem szerepel a 6.9 táblázataiban.</exception>
    /// <exception cref="TiltottAllapotValtasException">A váltás nem megengedett (BR-53).</exception>
    public AllapotValtas? Valt(
        int kuldesLogId,
        int? regi,
        int uj,
        ValtasForrasa forras,
        string? uzenet = null,
        int? kuldesFeladatId = null)
    {
        if (regi is { } r && !Ervenyes(r))
        {
            throw new ArgumentOutOfRangeException(nameof(regi), r, "Ismeretlen FolyamatStatusz-kód (SPEC 6.9).");
        }

        if (!Ervenyes(uj))
        {
            throw new ArgumentOutOfRangeException(nameof(uj), uj, "Ismeretlen FolyamatStatusz-kód (SPEC 6.9).");
        }

        if (regi == uj && Osztaly(uj) != StatuszOsztaly.Regi)
        {
            return null;
        }

        if (!Megengedett(regi, uj, forras))
        {
            throw new TiltottAllapotValtasException(regi, uj, forras);
        }

        return new AllapotValtas(kuldesLogId, regi, uj, _ido.GetUtcNow(), forras, uzenet, kuldesFeladatId);
    }

    private static bool LezartNemSikeresE(int kod) =>
        Ervenyes(kod) && Osztaly(kod) is StatuszOsztaly.Hibas or StatuszOsztaly.Egyeztetesre;
}

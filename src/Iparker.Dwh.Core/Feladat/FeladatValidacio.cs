using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Idoszak;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A feladat-validáció (FR-19, SPEC 5.2, pontosítás 0.11): érvényes-e egy feladat az adott pillanatban. A worker a
/// végrehajtás előtt ezzel validál újra; a webes admin modul ugyanezeket a szabályokat valósítja meg (közös DLL nincs,
/// a szabálytábla a rendszerterv „Integrációs szerződés” fejezetében van). A szerepkört nem ellenőrzi: azt csak a
/// felület ismeri (11.3). IO-mentes.
/// </summary>
public static class FeladatValidacio
{
    /// <summary>A <c>KuldesFeladat.Indoklas</c> oszlop hossza (8.2).</summary>
    public const int IndoklasMaxHossz = 1000;

    private enum AdatkorIgeny
    {
        Kotelezo,
        Opcionalis,
        Tilos,
    }

    [Flags]
    private enum Parameter
    {
        Nincs = 0,
        KuldesLogId = 1,
        Idoszak = 2,
        DwhForras = 4,
        ElonezetFeladatId = 8,
    }

    /// <summary>
    /// Ellenőrzi a feladatot.
    /// </summary>
    /// <param name="keres">A feladat.</param>
    /// <param name="kuldesek">
    /// A feladat adatkörének küldései (adatkör nélküli feladatnál mindegyik adatköré), tetszőleges sorrendben; más
    /// adatkör küldései kimaradnak.
    /// </param>
    /// <param name="tegnap">Az üzleti időzóna szerinti tegnapi nap (<see cref="UzletiNap.Tegnap"/>).</param>
    /// <returns>Érvényes (az időszakkal, ahol értelmezett) vagy érvénytelen az okokkal.</returns>
    public static FeladatValidacioEredmeny Ellenoriz(
        FeladatKeres keres,
        IReadOnlyCollection<FeladatKuldes> kuldesek,
        DateOnly tegnap)
    {
        ArgumentNullException.ThrowIfNull(keres);
        ArgumentNullException.ThrowIfNull(kuldesek);

        // Az NY-08 lezárásáig nem indítható (SPEC 0.11).
        if (keres.Tipus == FeladatTipus.TeljesTablaKuldes)
        {
            return Ervenytelen([FeladatHibaOka.NemTamogatott]);
        }

        var okok = new List<FeladatHibaOka>();
        FormaiEllenorzes(keres, TipusSzabaly.Ehhez(keres.Tipus), tegnap, okok);
        if (okok.Count > 0)
        {
            return Ervenytelen(okok);
        }

        var sajat = kuldesek
            .Where(k => keres.AdatkorId is not { } a || k.AdatkorId == a)
            .OrderBy(k => k.KuldesLogId)
            .ToList();

        KuldesiIdoszak? idoszak = keres.Tipus switch
        {
            FeladatTipus.StatuszLekerdezes => StatuszLekerdezes(keres, sajat, okok),
            FeladatTipus.PotloKuldes => PotloKuldes(sajat, tegnap, okok),
            FeladatTipus.DryRun => DryRun(keres, sajat, tegnap, okok),
            FeladatTipus.Ujrakuldes => Ujrakuldes(keres, sajat, okok),
            FeladatTipus.LancUjrainditas => PotloKuldes(sajat, tegnap, okok), // FR-14 (0.28): azonnali küldés a BR-10 időszakra.
            FeladatTipus.KuldesLezarasa => KuldesLezarasa(keres, sajat, okok),
            FeladatTipus.LancIgazitas => LancIgazitas(keres, sajat, okok),
            _ => null, // NapiKuldes (a BR-51-et a végrehajtás kezeli), Kapcsolatteszt: mindig érvényes.
        };

        return okok.Count > 0 ? Ervenytelen(okok) : new FeladatValidacioEredmeny.Ervenyes(idoszak);
    }

    /// <summary>
    /// Egy adatkör küldésének feltétele a láncot módosító feladatok szabályával (BR-10, BR-13, BR-51, BR-55, BR-57): a
    /// napi küldés (FR-01) ezzel dönt adatkörönként, a végrehajtás idején, a zár alatt.
    /// </summary>
    /// <param name="kuldesek">Az adatkör küldései, tetszőleges sorrendben.</param>
    /// <param name="tegnap">Az üzleti időzóna szerinti tegnapi nap.</param>
    /// <returns>Érvényes a küldendő időszakkal, vagy érvénytelen az okokkal.</returns>
    public static FeladatValidacioEredmeny KuldesElott(IReadOnlyCollection<FeladatKuldes> kuldesek, DateOnly tegnap)
    {
        ArgumentNullException.ThrowIfNull(kuldesek);
        var sajat = kuldesek.OrderBy(k => k.KuldesLogId).ToList();
        var okok = new List<FeladatHibaOka>();
        var idoszak = PotloKuldes(sajat, tegnap, okok);
        return okok.Count > 0 ? Ervenytelen(okok) : new FeladatValidacioEredmeny.Ervenyes(idoszak);
    }

    private static FeladatValidacioEredmeny.Ervenytelen Ervenytelen(List<FeladatHibaOka> okok) =>
        new(okok.Distinct().ToList());

    // A típustól és a küldésektől független ellenőrzések: forrás, adatkör, indoklás, paraméterek, időszak.
    private static void FormaiEllenorzes(FeladatKeres keres, TipusSzabaly szabaly, DateOnly tegnap, List<FeladatHibaOka> okok)
    {
        var forrasRendben = keres.Forras switch
        {
            FeladatForras.Utemezett => szabaly.Utemezett,
            FeladatForras.Kezi => szabaly.Kezi,
            _ => false,
        };
        if (!forrasRendben)
        {
            okok.Add(FeladatHibaOka.NemMegengedettForras);
        }

        switch (szabaly.Adatkor, keres.AdatkorId)
        {
            case (AdatkorIgeny.Kotelezo, null):
                okok.Add(FeladatHibaOka.AdatkorHianyzik);
                break;
            case (AdatkorIgeny.Tilos, not null):
                okok.Add(FeladatHibaOka.AdatkorNemAdhatoMeg);
                break;
            case (_, { } id) when AdatkorLeirok.Osszes.All(a => a.AdatkorId != id):
                okok.Add(FeladatHibaOka.IsmeretlenAdatkor);
                break;
        }

        if (szabaly.IndoklasKell && string.IsNullOrWhiteSpace(keres.Indoklas))
        {
            okok.Add(FeladatHibaOka.IndoklasHianyzik);
        }

        if (keres.Indoklas?.Length > IndoklasMaxHossz)
        {
            okok.Add(FeladatHibaOka.IndoklasTulHosszu);
        }

        var nemErtelmezett =
            (keres.KuldesLogId is not null && !szabaly.Parameterek.HasFlag(Parameter.KuldesLogId))
            || ((keres.Tol is not null || keres.Ig is not null) && !szabaly.Parameterek.HasFlag(Parameter.Idoszak))
            || (keres.DwhForras is not null && !szabaly.Parameterek.HasFlag(Parameter.DwhForras))
            || (keres.ElonezetFeladatId is not null && !szabaly.Parameterek.HasFlag(Parameter.ElonezetFeladatId));
        if (nemErtelmezett)
        {
            okok.Add(FeladatHibaOka.NemErtelmezettParameter);
        }
        else if (szabaly.Parameterek.HasFlag(Parameter.Idoszak))
        {
            IdoszakEllenorzes(keres, kotelezo: szabaly.Parameterek.HasFlag(Parameter.DwhForras), tegnap, okok);
        }

        if (szabaly.Parameterek.HasFlag(Parameter.DwhForras) && keres.DwhForras is null)
        {
            okok.Add(FeladatHibaOka.DwhForrasHianyzik);
        }
    }

    // Dry-runnál opcionális (FR-12), lánc-igazításnál kötelező (FR-21); mindkettőnél tol ≤ ig ≤ tegnap (R-18, BR-15).
    private static void IdoszakEllenorzes(FeladatKeres keres, bool kotelezo, DateOnly tegnap, List<FeladatHibaOka> okok)
    {
        if (keres is { Tol: null, Ig: null } && !kotelezo)
        {
            return;
        }

        if (keres is not { Tol: { } tol, Ig: { } ig })
        {
            okok.Add(FeladatHibaOka.IdoszakHianyos);
            return;
        }

        if (tol > ig)
        {
            okok.Add(FeladatHibaOka.IdoszakForditott);
        }

        if (!IdoszakSzabaly.IgMegengedett(ig, tegnap))
        {
            okok.Add(FeladatHibaOka.IdoszakJovobeli);
        }
    }

    private static KuldesiIdoszak? StatuszLekerdezes(FeladatKeres keres, List<FeladatKuldes> sajat, List<FeladatHibaOka> okok)
    {
        if (keres.KuldesLogId is null)
        {
            // Az ütemezett esti lekérdezésnél (FR-03) a függő küldés hiánya nem hiba: a feladat „nincs teendő”-vel zárul
            // (SPEC 5.2, pontosítás 0.24). A kézi kérésnél (FR-10) elutasítás.
            if (keres.Forras == FeladatForras.Kezi && !sajat.Any(StatuszLekerdezheto))
            {
                okok.Add(FeladatHibaOka.NincsFuggoKuldes);
            }

            return null;
        }

        if (Keres(sajat, keres.KuldesLogId, okok) is not { } kuldes)
        {
            return null;
        }

        if (!FuggoE(kuldes.FolyamatStatuszId))
        {
            okok.Add(FeladatHibaOka.KuldesNemFuggo);
        }

        if (string.IsNullOrWhiteSpace(kuldes.UzenetAzonosito))
        {
            okok.Add(FeladatHibaOka.NincsDokumentumAzonosito);
        }

        return null;
    }

    private static KuldesiIdoszak? PotloKuldes(List<FeladatKuldes> sajat, DateOnly tegnap, List<FeladatHibaOka> okok)
    {
        LancotModositoBlokkolok(sajat, okok);
        return SzamoltIdoszak(sajat, tegnap, okok);
    }

    private static KuldesiIdoszak? DryRun(FeladatKeres keres, List<FeladatKuldes> sajat, DateOnly tegnap, List<FeladatHibaOka> okok) =>
        keres is { Tol: { } tol, Ig: { } ig }
            ? new KuldesiIdoszak(tol, ig)
            : SzamoltIdoszak(sajat, tegnap, okok);

    // BR-40: az utolsó sikeres küldés időszaka.
    private static KuldesiIdoszak? Ujrakuldes(FeladatKeres keres, List<FeladatKuldes> sajat, List<FeladatHibaOka> okok)
    {
        LancotModositoBlokkolok(sajat, okok);
        var utolsoSikeres = UtolsoSikeres(sajat);
        if (utolsoSikeres is null)
        {
            okok.Add(FeladatHibaOka.NincsSikeresKuldes);
        }

        if (keres.KuldesLogId is not null
            && Keres(sajat, keres.KuldesLogId, okok) is { } kuldes
            && kuldes.KuldesLogId != utolsoSikeres?.KuldesLogId)
        {
            okok.Add(FeladatHibaOka.NemUtolsoSikeres);
        }

        return utolsoSikeres?.Idoszak;
    }

    // FR-15: csak az állapotgép által megengedett kézi lezárás (901 → 902).
    private static KuldesiIdoszak? KuldesLezarasa(FeladatKeres keres, List<FeladatKuldes> sajat, List<FeladatHibaOka> okok)
    {
        if (keres.KuldesLogId is null)
        {
            okok.Add(FeladatHibaOka.KuldesHianyzik);
            return null;
        }

        if (Keres(sajat, keres.KuldesLogId, okok) is { } kuldes
            && !AllapotGep.Megengedett(kuldes.FolyamatStatuszId, Elvetve, ValtasForrasa.AdminLezaras))
        {
            okok.Add(FeladatHibaOka.KuldesNemZarhatoLe);
        }

        return null;
    }

    // BR-59d: futó vagy függő küldésnél nem indítható; a 903 nem blokkol, mert a lánc-igazítás rendezi.
    private static KuldesiIdoszak? LancIgazitas(FeladatKeres keres, List<FeladatKuldes> sajat, List<FeladatHibaOka> okok)
    {
        if (sajat.Any(k => FolyamatbanE(k.FolyamatStatuszId)))
        {
            okok.Add(FeladatHibaOka.FolyamatbanLevoKuldes);
        }

        return new KuldesiIdoszak(keres.Tol!.Value, keres.Ig!.Value);
    }

    // A láncot módosító feladatok blokkolói (BR-51, BR-55, BR-57, SPEC 0.11). A 903 és a 901 csak az utolsó sikeres
    // küldés után blokkol: egy későbbi sikeres küldés után a lánc már továbblépett.
    private static void LancotModositoBlokkolok(List<FeladatKuldes> sajat, List<FeladatHibaOka> okok)
    {
        if (sajat.Any(k => FolyamatbanE(k.FolyamatStatuszId)))
        {
            okok.Add(FeladatHibaOka.FolyamatbanLevoKuldes);
        }

        var utolsoSikeresId = UtolsoSikeres(sajat)?.KuldesLogId ?? int.MinValue;
        var utana = sajat.Where(k => k.KuldesLogId > utolsoSikeresId).ToList();
        if (utana.Any(k => k.FolyamatStatuszId == Bizonytalan))
        {
            okok.Add(FeladatHibaOka.BizonytalanKuldes);
        }

        if (utana.Any(k => k.FolyamatStatuszId == Megszakadt && k.FeltoltesKozbenMegszakadt))
        {
            okok.Add(FeladatHibaOka.MegszakadtFeltoltes);
        }
    }

    // BR-10, BR-13.
    private static KuldesiIdoszak? SzamoltIdoszak(List<FeladatKuldes> sajat, DateOnly tegnap, List<FeladatHibaOka> okok)
    {
        switch (IdoszakSzabaly.Szamol(UtolsoSikeres(sajat)?.Idoszak.Ig, tegnap))
        {
            case IdoszakEredmeny.Kuldendo k:
                return k.Idoszak;
            case IdoszakEredmeny.Naprakesz:
                okok.Add(FeladatHibaOka.LancNaprakesz);
                return null;
            default:
                okok.Add(FeladatHibaOka.NincsSikeresKuldes);
                return null;
        }
    }

    private static FeladatKuldes? Keres(List<FeladatKuldes> sajat, int? kuldesLogId, List<FeladatHibaOka> okok)
    {
        var kuldes = sajat.Find(k => k.KuldesLogId == kuldesLogId);
        if (kuldes is null)
        {
            okok.Add(FeladatHibaOka.KuldesNemTalalhato);
        }

        return kuldes;
    }

    private static FeladatKuldes? UtolsoSikeres(List<FeladatKuldes> sajat) =>
        sajat.LastOrDefault(k => SikeresE(k.FolyamatStatuszId));

    // Függő: feltöltve, a DWH-státusz lekérdezhető (FR-03, FR-10).
    private static bool FuggoE(int statusz) => statusz is Feltoltve or Feldolgozas;

    private static bool StatuszLekerdezheto(FeladatKuldes k) =>
        FuggoE(k.FolyamatStatuszId) && !string.IsNullOrWhiteSpace(k.UzenetAzonosito);

    // A típusonkénti formai szabályok (SPEC 5.2, 8.2, pontosítás 0.11).
    private sealed record TipusSzabaly(AdatkorIgeny Adatkor, bool IndoklasKell, Parameter Parameterek, bool Utemezett, bool Kezi)
    {
        public static TipusSzabaly Ehhez(FeladatTipus tipus) => tipus switch
        {
            FeladatTipus.NapiKuldes => new(AdatkorIgeny.Opcionalis, false, Parameter.Nincs, Utemezett: true, Kezi: false),
            FeladatTipus.StatuszLekerdezes => new(AdatkorIgeny.Opcionalis, false, Parameter.KuldesLogId, Utemezett: true, Kezi: true),
            FeladatTipus.PotloKuldes => KeziTipus(false, Parameter.Nincs),
            FeladatTipus.DryRun => KeziTipus(false, Parameter.Idoszak),
            FeladatTipus.Ujrakuldes => KeziTipus(true, Parameter.KuldesLogId),
            FeladatTipus.LancUjrainditas => KeziTipus(true, Parameter.Nincs),
            FeladatTipus.KuldesLezarasa => KeziTipus(true, Parameter.KuldesLogId),
            FeladatTipus.Kapcsolatteszt => new(AdatkorIgeny.Tilos, false, Parameter.Nincs, Utemezett: false, Kezi: true),
            FeladatTipus.TeljesTablaKuldes => KeziTipus(true, Parameter.Nincs),
            FeladatTipus.LancIgazitas => KeziTipus(true, Parameter.Idoszak | Parameter.DwhForras | Parameter.ElonezetFeladatId),
            _ => throw new ArgumentOutOfRangeException(nameof(tipus), tipus, "Ismeretlen feladattípus."),
        };

        private static TipusSzabaly KeziTipus(bool indoklasKell, Parameter parameterek) =>
            new(AdatkorIgeny.Kotelezo, indoklasKell, parameterek, Utemezett: false, Kezi: true);
    }
}

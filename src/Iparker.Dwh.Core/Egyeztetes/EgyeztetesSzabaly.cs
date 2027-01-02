using System.Globalization;
using Iparker.Dwh.Core.Allapot;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Az automatikus egyeztetés döntéslogikája (SPEC 6.9a: BR-57 – BR-59c) és a kézi lánc-igazítás előnézete (BR-59d).
/// IO-mentes: a küldéseket és a DWH szerinti intervallumot bemenetként kapja, és csak javaslatot ad; minden váltás az
/// állapotgépen megy át (BR-52, BR-53).
/// </summary>
/// <param name="gep">Az állapotgép.</param>
public sealed class EgyeztetesSzabaly(AllapotGep gep)
{
    /// <summary>Adatkörönként naponta legfeljebb ennyi automatikus egyeztetés futhat (BR-59b).</summary>
    public const int NapiKorlat = 2;

    private readonly AllapotGep _gep = gep ?? throw new ArgumentNullException(nameof(gep));

    /// <summary>
    /// Összeveti a DWH szerinti utolsó sikeres intervallumot (<c>[A, B]</c>) egy adatkör küldéseivel (BR-59).
    /// </summary>
    /// <param name="kuldesek">Az adatkör küldései, tetszőleges sorrendben.</param>
    /// <param name="dwh">A DWH szerinti utolsó sikeres intervallum.</param>
    /// <param name="mod">
    /// <see cref="ValtasForrasa.Egyeztetes"/> (automatikus, napi korláttal) vagy
    /// <see cref="ValtasForrasa.LancIgazitas"/> (kézi, FR-21, korlát nélkül).
    /// </param>
    /// <param name="maiEgyeztetesekSzama">
    /// Az adatkörben az üzleti napon (Europe/Budapest) már lefutott, javítást végző automatikus egyeztetések száma
    /// (BR-59b); lánc-igazításnál nem számít.
    /// </param>
    /// <param name="kuldesFeladatId">A kiváltó feladat, ha van.</param>
    /// <param name="indoklas">
    /// Lánc-igazításnál a kérő indoklása; minden érintett küldés eseményüzenetébe kerül (BR-59d, pontosítás 0.29).
    /// Automatikus egyeztetésnél nem értelmezett.
    /// </param>
    /// <returns>A döntés; semmit nem módosít.</returns>
    /// <exception cref="ArgumentOutOfRangeException">A mód nem egyeztetés és nem lánc-igazítás.</exception>
    public EgyeztetesDontes Dont(
        IReadOnlyCollection<KuldesAllapot> kuldesek,
        DwhIntervallum dwh,
        ValtasForrasa mod,
        int maiEgyeztetesekSzama,
        int? kuldesFeladatId = null,
        string? indoklas = null)
    {
        ArgumentNullException.ThrowIfNull(kuldesek);
        ArgumentNullException.ThrowIfNull(dwh);
        if (mod is not (ValtasForrasa.Egyeztetes or ValtasForrasa.LancIgazitas))
        {
            throw new ArgumentOutOfRangeException(nameof(mod), mod, "Csak egyeztetés vagy lánc-igazítás lehet.");
        }

        if (mod == ValtasForrasa.Egyeztetes && maiEgyeztetesekSzama >= NapiKorlat)
        {
            return new EgyeztetesDontes.Blokkolt(BlokkolasOka.NapiKorlatElerve);
        }

        // Futó vagy függő küldés mellett a lánc nem igazítható (BR-51, BR-59d).
        if (kuldesek.Any(k => FolyamatbanE(k.FolyamatStatuszId)))
        {
            return new EgyeztetesDontes.Blokkolt(BlokkolasOka.FolyamatbanLevoKuldes);
        }

        var rendezett = kuldesek.OrderBy(k => k.KuldesLogId).ToList();
        var utolsoSikeres = rendezett.LastOrDefault(k => SikeresE(k.FolyamatStatuszId));

        // A kliens is így tudja: a 203 más okból jött (BR-59, második ág).
        if (utolsoSikeres is not null && utolsoSikeres.Idoszak == dwh.Idoszak)
        {
            return new EgyeztetesDontes.NincsTeendo(utolsoSikeres.KuldesLogId);
        }

        if (utolsoSikeres is not null && utolsoSikeres.Idoszak.Ig > dwh.Idoszak.Ig)
        {
            return new EgyeztetesDontes.Blokkolt(BlokkolasOka.KliensElorebbTart);
        }

        if (rendezett.Count == 0 || dwh.Idoszak.Ig > rendezett.Max(k => k.Idoszak.Ig))
        {
            return new EgyeztetesDontes.Blokkolt(BlokkolasOka.DwhElorebbTart);
        }

        var igazolt = rendezett.LastOrDefault(k =>
            k.KuldesLogId > (utolsoSikeres?.KuldesLogId ?? int.MinValue)
            && k.Idoszak == dwh.Idoszak
            && Igazolhato(k.FolyamatStatuszId, mod));
        if (igazolt is null)
        {
            return new EgyeztetesDontes.Blokkolt(BlokkolasOka.NincsIlyenKuldes);
        }

        // BR-59a: checksum nélkül a folytatás a lánckezdőre épülne; pontosítás 0.25.
        if (string.IsNullOrWhiteSpace(igazolt.Checksum))
        {
            return new EgyeztetesDontes.Blokkolt(BlokkolasOka.HianyzoChecksum);
        }

        return Javit(rendezett, igazolt, dwh, mod, kuldesFeladatId, indoklas);
    }

    /// <summary>
    /// Egy 903-as (BR-57) vagy 901-es (BR-55) küldés egyeztetése a csomagnév alapján (BR-58/1).
    /// </summary>
    /// <param name="kuldes">A küldés.</param>
    /// <param name="eredmeny">A <c>GetDocumentStatusByFilename</c> eredménye.</param>
    /// <param name="dwhUzenet">A DWH nyers válasza, ha van; az eseménybe kerül.</param>
    /// <param name="kuldesFeladatId">A kiváltó feladat, ha van.</param>
    /// <returns>
    /// A váltás, vagy <see langword="null"/>, ha a küldés állapota marad. Ha a DWH ismeri a csomagot, az új állapot 3:
    /// a végleges állapotot a státuszlekérdezés adja. A 901-es küldés, amelyet a DWH nem ismer, 901 marad, a következő
    /// küldés indulhat (BR-55); a 903-as elvetett lesz. Ha a lekérdezés nem érhető el, nincs váltás: a következő küldés
    /// 203-as válasza alapján a <see cref="Dont"/> dönt.
    /// </returns>
    /// <exception cref="ArgumentException">A küldés nem 903-as és nem 901-es.</exception>
    public AllapotValtas? CsomagnevAlapjan(
        KuldesAllapot kuldes,
        CsomagnevEredmeny eredmeny,
        string? dwhUzenet = null,
        int? kuldesFeladatId = null)
    {
        ArgumentNullException.ThrowIfNull(kuldes);
        var regi = kuldes.FolyamatStatuszId;
        if (regi is not (Bizonytalan or Megszakadt))
        {
            throw new ArgumentException("Csomagnév szerinti egyeztetés csak 903-as vagy 901-es küldésre (BR-57, BR-55).", nameof(kuldes));
        }

        int? uj = eredmeny switch
        {
            CsomagnevEredmeny.Ismeri => Feltoltve,
            CsomagnevEredmeny.NemIsmeri when regi == Bizonytalan => Elvetve,
            _ => null,
        };

        if (uj is not { } u)
        {
            return null;
        }

        var uzenet = Osszefuz(
            u == Feltoltve ? "A DWH ismeri a csomagnevet (BR-58)." : "A DWH nem ismeri a csomagnevet (BR-58).",
            dwhUzenet);
        return _gep.Valt(kuldes.KuldesLogId, regi, u, ValtasForrasa.Egyeztetes, uzenet, kuldesFeladatId);
    }

    // Automatikus egyeztetésnél csak a 903, 60, 901 (BR-59); kézi lánc-igazításnál minden lezárt, nem sikeres vagy
    // egyeztetésre váró küldés (BR-59d).
    private static bool Igazolhato(int statusz, ValtasForrasa mod) => mod == ValtasForrasa.Egyeztetes
        ? statusz is Bizonytalan or SikertelenFeltoltes or Megszakadt
        : Ervenyes(statusz) && Osztaly(statusz) is StatuszOsztaly.Hibas or StatuszOsztaly.Egyeztetesre;

    private static string Osszefuz(string alap, string? kiegeszites) =>
        string.IsNullOrWhiteSpace(kiegeszites) ? alap : $"{alap} {kiegeszites}";

    private static string? Indoklas(string? indoklas) =>
        string.IsNullOrWhiteSpace(indoklas) ? null : "Indoklás: " + indoklas.Trim();

    private static string KeziKiegeszites(string? regi, string? uj, string? indoklas)
    {
        var azonosito = uj is null
            ? $"UzenetAzonosito: {regi} (marad)."
            : $"UzenetAzonosito: {(string.IsNullOrEmpty(regi) ? "(üres)" : regi)} → {uj}.";
        return Osszefuz(azonosito, Indoklas(indoklas));
    }

    private static string Nap(DateOnly nap) => nap.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private EgyeztetesDontes.Javitas Javit(
        List<KuldesAllapot> rendezett,
        KuldesAllapot igazolt,
        DwhIntervallum dwh,
        ValtasForrasa mod,
        int? kuldesFeladatId,
        string? indoklas)
    {
        var kezi = mod == ValtasForrasa.LancIgazitas;

        // A 2026-12-18-i kézi javítás mintája (R-21); a meglévő DWH documentId nem íródik felül.
        var id = igazolt.KuldesLogId.ToString(CultureInfo.InvariantCulture);
        string? ujUzenetAzonosito = null;
        if (string.IsNullOrEmpty(igazolt.UzenetAzonosito))
        {
            ujUzenetAzonosito = kezi ? $"KEZI-{id}-DWH203" : $"DWH203-{id}";
        }

        // Kézi lánc-igazításnál az UzenetAzonosito régi és új értéke és az indoklás is az eseménybe kerül (0.29).
        var keziKiegeszites = kezi ? KeziKiegeszites(igazolt.UzenetAzonosito, ujUzenetAzonosito, indoklas) : null;
        var indoklasKiegeszites = kezi ? Indoklas(indoklas) : null;
        var intervallum = string.Create(
            CultureInfo.InvariantCulture,
            $"[{Nap(dwh.Idoszak.Tol)} - {Nap(dwh.Idoszak.Ig)}], forrás: {dwh.Forras}.");
        var valtasok = new List<AllapotValtas>();

        var igazoltUzenet = Osszefuz(
            (kezi ? "DWH által igazolt (kézi) " : "DWH által igazolt ") + intervallum,
            dwh.Uzenet);
        igazoltUzenet = Osszefuz(igazoltUzenet, keziKiegeszites);
        valtasok.Add(_gep.Valt(igazolt.KuldesLogId, igazolt.FolyamatStatuszId, Sikeres, mod, igazoltUzenet, kuldesFeladatId)!);

        // A rá épülő, 203-mal (vagy 210-zel) elutasított küldések elvetettek (BR-59).
        var elvetesUzenet = string.Create(
            CultureInfo.InvariantCulture,
            $"Elvetve: a DWH által igazolt {igazolt.KuldesLogId} küldésre épült (BR-59).");
        elvetesUzenet = Osszefuz(elvetesUzenet, indoklasKiegeszites);
        foreach (var k in rendezett.Where(k =>
            k.KuldesLogId > igazolt.KuldesLogId && k.FolyamatStatuszId is HibasIdoIntervallum or CsomagHibas))
        {
            valtasok.Add(_gep.Valt(k.KuldesLogId, k.FolyamatStatuszId, Elvetve, mod, elvetesUzenet, kuldesFeladatId)!);
        }

        return new EgyeztetesDontes.Javitas(
            valtasok,
            igazolt.KuldesLogId,
            ujUzenetAzonosito,
            igazolt.Checksum!,
            dwh.Idoszak.Ig.AddDays(1));
    }
}

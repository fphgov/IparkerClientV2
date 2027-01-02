using System.Globalization;
using System.Text;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// A kézi lánc-igazítás (FR-21, BR-59d, pontosítás 0.29): előnézet, ha a feladatnak nincs <c>ElonezetFeladatId</c>-ja,
/// különben a hivatkozott előnézet végrehajtása. A döntés az <see cref="EgyeztetesSzabaly"/>-é
/// (<see cref="ValtasForrasa.LancIgazitas"/>, napi korlát nélkül). Az előnézet semmit nem ír; a végrehajtás csak akkor fut,
/// ha az előnézet kész, azonos adatkörű és paraméterű, és a <c>KuldesLog</c> ujjlenyomata azóta nem változott. IO-mentes.
/// </summary>
public sealed class KeziLancIgazitas
{
    /// <summary>Az <c>ERRORS</c> sor <c>MSGDATA</c>-ja a végrehajtáskor (BR-59d: visszakövethetőség).</summary>
    public const string HibaMsgData = "Lánc-igazítás";

    private readonly IEgyeztetesRepository _repo;
    private readonly IKuldesFeladatRepository _feladatok;
    private readonly EgyeztetesSzabaly _szabaly;
    private readonly IHibaNaplo _hibaNaplo;

    /// <summary>Létrehozza a lánc-igazítást.</summary>
    /// <param name="repo">A küldések és a javítás végrehajtása.</param>
    /// <param name="feladatok">A feladatok (az előnézet beolvasása).</param>
    /// <param name="szabaly">A döntéslogika.</param>
    /// <param name="hibaNaplo">Az <c>ERRORS</c> hibanapló.</param>
    public KeziLancIgazitas(IEgyeztetesRepository repo, IKuldesFeladatRepository feladatok, EgyeztetesSzabaly szabaly, IHibaNaplo hibaNaplo)
    {
        ArgumentNullException.ThrowIfNull(repo);
        ArgumentNullException.ThrowIfNull(feladatok);
        ArgumentNullException.ThrowIfNull(szabaly);
        ArgumentNullException.ThrowIfNull(hibaNaplo);
        _repo = repo;
        _feladatok = feladatok;
        _szabaly = szabaly;
        _hibaNaplo = hibaNaplo;
    }

    /// <summary>Az előnézet vagy a végrehajtás, a feladat <c>ElonezetFeladatId</c>-ja szerint.</summary>
    /// <param name="feladat">Az újravalidált <c>LancIgazitas</c> feladat (FR-19).</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <exception cref="ArgumentException">
    /// A feladat nem lánc-igazítás, vagy hiányzik az adatköre, az időszaka vagy a forrása; a validáció ezt kizárja.
    /// </exception>
    public Task<LancIgazitasEredmeny> VegrehajtAsync(VegrehajtandoFeladat feladat, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(feladat);
        var k = feladat.Keres;
        if (k.Tipus != FeladatTipus.LancIgazitas)
        {
            throw new ArgumentException("Csak LancIgazitas feladat lehet.", nameof(feladat));
        }

        // A validáció (FR-19, 8.2) az adatkört, a DWH szerinti időszakot és a forrást kötelezőnek ellenőrzi.
        var adatkorId = k.AdatkorId ?? throw new ArgumentException("A lánc-igazításnak adatköre kell legyen (FR-19).", nameof(feladat));
        var idoszak = feladat.Idoszak ?? throw new ArgumentException("A lánc-igazításnak időszaka kell legyen (FR-21).", nameof(feladat));
        var forras = k.DwhForras ?? throw new ArgumentException("A lánc-igazításnak forrása kell legyen (FR-21).", nameof(feladat));
        var dwh = new DwhIntervallum(idoszak, forras, null);

        return k.ElonezetFeladatId is { } elonezetId
            ? VegrehajtasAsync(feladat, adatkorId, dwh, elonezetId, cancellationToken)
            : ElonezetAsync(feladat, adatkorId, dwh, cancellationToken);
    }

    private static string Nap(DateOnly nap) => nap.ToString("yyyyMMdd", CultureInfo.InvariantCulture);

    private static string Intervallum(DwhIntervallum dwh) =>
        $"[{Nap(dwh.Idoszak.Tol)} - {Nap(dwh.Idoszak.Ig)}], forrás: {dwh.Forras}";

    private static string Lista(IEnumerable<int> idk)
    {
        var lista = idk.Select(i => i.ToString(CultureInfo.InvariantCulture)).ToList();
        return lista.Count == 0 ? "nincs" : string.Join(", ", lista);
    }

    private static string ElonezetSzoveg(EgyeztetesDontes.Javitas javitas, IReadOnlyList<KuldesAllapot> kuldesek, DwhIntervallum dwh)
    {
        var igazolt = kuldesek.Single(x => x.KuldesLogId == javitas.IgazoltKuldesLogId);
        var azonosito = javitas.UjUzenetAzonosito is { } uj
            ? $"(üres) → {uj}"
            : $"{igazolt.UzenetAzonosito} (marad)";
        var elvetett = javitas.Valtasok.Where(v => v.UjStatusz == Elvetve)
            .Select(v => string.Create(CultureInfo.InvariantCulture, $"{v.KuldesLogId} ({v.RegiStatusz} → {Elvetve})"))
            .ToList();
        var igazoltValtas = javitas.Valtasok.Single(v => v.UjStatusz == Sikeres);

        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"Lánc-igazítás előnézete (BR-59d): a DWH szerinti utolsó sikeres intervallum {Intervallum(dwh)}.\n");
        sb.Append(CultureInfo.InvariantCulture, $"Sikeres, DWH által igazolt (kézi): {igazolt.KuldesLogId} ({igazoltValtas.RegiStatusz} → {Sikeres}), UzenetAzonosito: {azonosito}.\n");
        sb.Append(CultureInfo.InvariantCulture, $"Elvetve: {(elvetett.Count == 0 ? "nincs" : string.Join(", ", elvetett))}.\n");
        sb.Append(CultureInfo.InvariantCulture, $"A lánc a {igazolt.KuldesLogId} küldés checksumjára épül tovább ({javitas.ElozoChecksum}, BR-59a); a következő küldés {javitas.KovetkezoTol:yyyy-MM-dd}-tól (BR-10).\n");
        sb.Append(KuldesLogUjjlenyomat.Elotag).Append(KuldesLogUjjlenyomat.Szamol(kuldesek));
        return sb.ToString();
    }

    private static string NemJavithatoSzoveg(EgyeztetesDontes dontes, DwhIntervallum dwh) => dontes switch
    {
        EgyeztetesDontes.NincsTeendo n => string.Create(
            CultureInfo.InvariantCulture,
            $"Lánc-igazítás előnézete (BR-59d): a DWH szerinti utolsó sikeres intervallum {Intervallum(dwh)} a kliens szerint is az ({n.SikeresKuldesLogId}); nincs teendő."),
        EgyeztetesDontes.Blokkolt b => string.Create(
            CultureInfo.InvariantCulture,
            $"Lánc-igazítás előnézete (BR-59d): a DWH szerinti utolsó sikeres intervallum {Intervallum(dwh)}; a lánc így nem igazítható ({b.Ok})."),
        _ => throw new InvalidOperationException("Ismeretlen egyeztetési döntés: " + dontes.GetType().Name),
    };

    // A hivatkozott előnézet ellenőrzése (0.29); hiba esetén az elutasítás szövege.
    private static string? ElonezetHiba(TaroltFeladat? elonezet, int elonezetId, int adatkorId, FeladatKeres keres)
    {
        var id = elonezetId.ToString(CultureInfo.InvariantCulture);
        if (elonezet is null)
        {
            return $"A(z) {id} előnézet-feladat nem található.";
        }

        if (!string.Equals(elonezet.Tipus, nameof(FeladatTipus.LancIgazitas), StringComparison.Ordinal)
            || !FeladatParameterek.Beolvas(elonezet.Parameterek, out var p)
            || p.ElonezetFeladatId is not null)
        {
            return $"A(z) {id} feladat nem lánc-igazítás előnézete.";
        }

        if (!string.Equals(elonezet.Allapot, FeladatAllapot.Kesz, StringComparison.Ordinal))
        {
            return $"A(z) {id} előnézet nem kész (állapota {elonezet.Allapot}); csak javítható, kész előnézet hajtható végre.";
        }

        if (elonezet.AdatkorId != adatkorId)
        {
            return $"A(z) {id} előnézet más adatkörre szól.";
        }

        if (p.Tol != keres.Tol || p.Ig != keres.Ig || p.DwhForras != keres.DwhForras)
        {
            return $"A(z) {id} előnézet időszaka vagy forrása eltér a végrehajtásétól.";
        }

        return KuldesLogUjjlenyomat.Kiolvas(elonezet.EredmenyUzenet) is null
            ? $"A(z) {id} előnézet eredményében nincs ujjlenyomat."
            : null;
    }

    private static LancIgazitasEredmeny Elavult(int adatkorId, int elonezetId) => new(
        LancIgazitasKimenet.ElavultElonezet,
        adatkorId,
        string.Create(CultureInfo.InvariantCulture, $"Lánc-igazítás (BR-59d): a küldési napló a(z) {elonezetId} előnézet óta megváltozott; a végrehajtás leállt, új előnézet kell."),
        elonezetId);

    private async Task<LancIgazitasEredmeny> ElonezetAsync(
        VegrehajtandoFeladat feladat,
        int adatkorId,
        DwhIntervallum dwh,
        CancellationToken cancellationToken)
    {
        // Az előnézet nem módosít semmit, ERRORS sort sem ír (BR-59d, 0.29).
        var kuldesek = await _repo.EgyeztetesKuldesekAsync(adatkorId, cancellationToken).ConfigureAwait(false);
        var dontes = _szabaly.Dont(kuldesek, dwh, ValtasForrasa.LancIgazitas, 0, feladat.KuldesFeladatId, feladat.Keres.Indoklas);
        return dontes is EgyeztetesDontes.Javitas javitas
            ? new LancIgazitasEredmeny(LancIgazitasKimenet.Elonezet, adatkorId, ElonezetSzoveg(javitas, kuldesek, dwh), null, javitas.IgazoltKuldesLogId)
            : new LancIgazitasEredmeny(LancIgazitasKimenet.NemJavithato, adatkorId, NemJavithatoSzoveg(dontes, dwh), null, null, (dontes as EgyeztetesDontes.Blokkolt)?.Ok);
    }

    private async Task<LancIgazitasEredmeny> VegrehajtasAsync(
        VegrehajtandoFeladat feladat,
        int adatkorId,
        DwhIntervallum dwh,
        int elonezetId,
        CancellationToken cancellationToken)
    {
        var elonezet = await _feladatok.LekerAsync(elonezetId, cancellationToken).ConfigureAwait(false);
        if (ElonezetHiba(elonezet, elonezetId, adatkorId, feladat.Keres) is { } hiba)
        {
            return new LancIgazitasEredmeny(LancIgazitasKimenet.ErvenytelenElonezet, adatkorId, "Lánc-igazítás (BR-59d): " + hiba, elonezetId);
        }

        // Az előnézet óta változott KuldesLog: új előnézet kell (BR-59d). Egy előnézet így csak egyszer hajtható végre.
        var kuldesek = await _repo.EgyeztetesKuldesekAsync(adatkorId, cancellationToken).ConfigureAwait(false);
        if (!string.Equals(KuldesLogUjjlenyomat.Szamol(kuldesek), KuldesLogUjjlenyomat.Kiolvas(elonezet!.EredmenyUzenet), StringComparison.Ordinal))
        {
            return Elavult(adatkorId, elonezetId);
        }

        // Azonos bemenetre a döntés azonos az előnézetével; a váltások és az események a végrehajtó feladatra hivatkoznak.
        var dontes = _szabaly.Dont(kuldesek, dwh, ValtasForrasa.LancIgazitas, 0, feladat.KuldesFeladatId, feladat.Keres.Indoklas);
        if (dontes is not EgyeztetesDontes.Javitas javitas)
        {
            return new LancIgazitasEredmeny(LancIgazitasKimenet.ErvenytelenElonezet, adatkorId, NemJavithatoSzoveg(dontes, dwh), elonezetId);
        }

        try
        {
            await _repo.EgyeztetestVegrehajtAsync(javitas, cancellationToken).ConfigureAwait(false);
        }
        catch (AllapotUtkozesException)
        {
            // Az ujjlenyomat ellenőrzése és az írás között változott egy küldés: semmi nem íródott ki (BR-52).
            return Elavult(adatkorId, elonezetId);
        }

        var elvetett = javitas.Valtasok.Where(v => v.UjStatusz == Elvetve).Select(v => v.KuldesLogId);
        var uzenet = string.Create(
            CultureInfo.InvariantCulture,
            $"Lánc-igazítás végrehajtva (BR-59d, előnézet: {elonezetId}): a DWH szerinti utolsó sikeres intervallum {Intervallum(dwh)}; a {javitas.IgazoltKuldesLogId} küldés sikeres (50), elvetve (902): {Lista(elvetett)}; a lánc {javitas.KovetkezoTol:yyyy-MM-dd}-tól folytatódik.");
        var indoklas = string.IsNullOrWhiteSpace(feladat.Keres.Indoklas) ? string.Empty : " Indoklás: " + feladat.Keres.Indoklas.Trim();
        await _hibaNaplo.RogzitAsync(new HibaBejegyzes(HibaMsgData, uzenet + indoklas, null, javitas.IgazoltKuldesLogId), cancellationToken).ConfigureAwait(false);
        return new LancIgazitasEredmeny(LancIgazitasKimenet.Vegrehajtva, adatkorId, uzenet, elonezetId, javitas.IgazoltKuldesLogId);
    }
}

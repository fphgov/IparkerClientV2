using System.Globalization;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Kuldes;
using Iparker.Dwh.Core.Statusz;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Az automatikus egyeztetés bekötése (FR-08, 6.9a): a 203-as hibaüzenetből kiolvasott DWH-intervallum (BR-58/3), a napi
/// korlát (BR-59b) és az <see cref="EgyeztetesSzabaly"/> döntése alapján a javítás végrehajtása egy tranzakcióban.
/// IO-mentes: az adatbázist a repó, a DWH-t a státuszlekérdezés éri el.
/// </summary>
/// <remarks>
/// Ha a lánc blokkolt, ha nincs teendő, vagy ha a 203-as szöveg nem értelmezhető, <c>ERRORS</c> sor is készül: admin
/// döntés vagy DWH support kell. Az e-mailes értesítés a T-3.15-ben.
/// </remarks>
public sealed class AutomatikusEgyeztetes : IAutomatikusEgyeztetes
{
    /// <summary>Az <c>ERRORS</c> sor <c>MSGDATA</c>-ja.</summary>
    public const string HibaMsgData = "DWH egyeztetés";

    private readonly IEgyeztetesRepository _repo;
    private readonly EgyeztetesSzabaly _szabaly;
    private readonly IHibaNaplo _hibaNaplo;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza az automatikus egyeztetést.</summary>
    /// <param name="repo">A küldések és a javítás végrehajtása.</param>
    /// <param name="szabaly">A döntéslogika.</param>
    /// <param name="hibaNaplo">Az <c>ERRORS</c> hibanapló.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az üzleti nap időzónája (Europe/Budapest, BR-59b).</param>
    public AutomatikusEgyeztetes(
        IEgyeztetesRepository repo,
        EgyeztetesSzabaly szabaly,
        IHibaNaplo hibaNaplo,
        TimeProvider ido,
        TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(repo);
        ArgumentNullException.ThrowIfNull(szabaly);
        ArgumentNullException.ThrowIfNull(hibaNaplo);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _repo = repo;
        _szabaly = szabaly;
        _hibaNaplo = hibaNaplo;
        _ido = ido;
        _zona = zona;
    }

    /// <summary>Indít-e egyeztetést az állapot: 203 vagy 210 (BR-58/3; pontosítás 0.25).</summary>
    /// <param name="statusz">A küldés DWH szerinti állapota.</param>
    public static bool KivaltoE(int statusz) => statusz is HibasIdoIntervallum or CsomagHibas;

    public async Task<EgyeztetesEredmeny?> HibanaplobolAsync(
        FeladatKuldes kuldes,
        int ujStatusz,
        string hibanaplo,
        int kuldesFeladatId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(kuldes);
        ArgumentNullException.ThrowIfNull(hibanaplo);
        if (!KivaltoE(ujStatusz))
        {
            return null;
        }

        var adatkor = StatuszLekerdezesEredmeny.Kod(kuldes.AdatkorId);
        var dwh = Hibauzenet203.Intervallum(hibanaplo);
        if (dwh is null)
        {
            // 210-nél a 203-as sor hiánya a szokásos eset: a csomag más okból hibás.
            if (ujStatusz != HibasIdoIntervallum)
            {
                return null;
            }

            const string NincsUzenet =
                "A 203-as küldés hibanaplójából a DWH szerinti utolsó sikeres intervallum nem olvasható ki (BR-58/3); automatikus egyeztetés nincs.";
            await HibatRogzitAsync(NincsUzenet, kuldes.KuldesLogId, cancellationToken).ConfigureAwait(false);
            return new EgyeztetesEredmeny(kuldes.KuldesLogId, adatkor, EgyeztetesKimenet.NincsIntervallum, null, null, NincsUzenet);
        }

        var kuldesek = await _repo.EgyeztetesKuldesekAsync(kuldes.AdatkorId, cancellationToken).ConfigureAwait(false);
        var mai = await _repo.MaiEgyeztetesekSzamaAsync(kuldes.AdatkorId, UzletiNap.Ma(_ido, _zona), cancellationToken).ConfigureAwait(false);
        var dontes = _szabaly.Dont(kuldesek, dwh, ValtasForrasa.Egyeztetes, mai, kuldesFeladatId);
        var intervallum = Intervallum(dwh.Idoszak);

        switch (dontes)
        {
            case EgyeztetesDontes.Javitas javitas:
                await _repo.EgyeztetestVegrehajtAsync(javitas, cancellationToken).ConfigureAwait(false);
                var elvetett = javitas.Valtasok.Where(v => v.UjStatusz == Elvetve).Select(v => v.KuldesLogId).ToList();
                var javitvaUzenet = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Automatikus egyeztetés (BR-59): a DWH szerinti utolsó sikeres intervallum {intervallum}; a {javitas.IgazoltKuldesLogId} küldés sikeres (50), elvetve (902): {(elvetett.Count == 0 ? "nincs" : string.Join(", ", elvetett))}; a lánc {javitas.KovetkezoTol:yyyy-MM-dd}-tól folytatódik.");
                return new EgyeztetesEredmeny(kuldes.KuldesLogId, adatkor, EgyeztetesKimenet.Javitva, dwh, dontes, javitvaUzenet);

            case EgyeztetesDontes.NincsTeendo nincs:
                var nincsUzenet = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Automatikus egyeztetés (BR-59): a DWH szerinti utolsó sikeres intervallum {intervallum} a kliens szerint is az ({nincs.SikeresKuldesLogId}); a 203 más okból jött, automatikus javítás nincs.");
                await HibatRogzitAsync(nincsUzenet, kuldes.KuldesLogId, cancellationToken).ConfigureAwait(false);
                return new EgyeztetesEredmeny(kuldes.KuldesLogId, adatkor, EgyeztetesKimenet.NincsTeendo, dwh, dontes, nincsUzenet);

            case EgyeztetesDontes.Blokkolt blokkolt:
                var blokkoltUzenet = string.Create(
                    CultureInfo.InvariantCulture,
                    $"Automatikus egyeztetés (BR-59): a DWH szerinti utolsó sikeres intervallum {intervallum}; a lánc blokkolt ({blokkolt.Ok}), admin döntés kell (FR-15, FR-21).");
                await HibatRogzitAsync(blokkoltUzenet, kuldes.KuldesLogId, cancellationToken).ConfigureAwait(false);
                return new EgyeztetesEredmeny(kuldes.KuldesLogId, adatkor, EgyeztetesKimenet.Blokkolt, dwh, dontes, blokkoltUzenet);

            default:
                throw new InvalidOperationException("Ismeretlen egyeztetési döntés: " + dontes.GetType().Name);
        }
    }

    private static string Intervallum(KuldesiIdoszak idoszak) =>
        string.Create(CultureInfo.InvariantCulture, $"[{idoszak.Tol:yyyyMMdd} - {idoszak.Ig:yyyyMMdd}]");

    private Task HibatRogzitAsync(string uzenet, int kuldesLogId, CancellationToken cancellationToken) =>
        _hibaNaplo.RogzitAsync(new HibaBejegyzes(HibaMsgData, uzenet, null, kuldesLogId), cancellationToken);
}

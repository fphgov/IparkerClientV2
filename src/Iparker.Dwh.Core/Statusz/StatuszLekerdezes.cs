using System.Globalization;
using System.Text;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Egyeztetes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Kuldes;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Statusz;

/// <summary>
/// A függő (3, 0) küldések DWH-státuszának lekérdezése (FR-03, FR-04, BR-51, BR-60c, BR-62). A státusz a
/// <c>GetDocumentStatus</c>-ból jön (<see cref="DwhStatuszErtelmezes"/>); az állapotváltás a repón, az állapotgépen át
/// megy, <see cref="ValtasForrasa.StatuszLekerdezes"/> forrással (BR-52, BR-53). Hibás státusznál a hibanapló a
/// <c>DwhHibanaplo</c>-ba és, a régi kliens szerint, az <c>ERRORS</c>-ba kerül (FR-04, BR-64).
/// </summary>
/// <remarks>
/// <para>
/// Polling nincs (BR-62, D-17): egy lekérdezésen belül csak az átmeneti hibára van újrapróbálás (BR-60), a feltöltés
/// beállításaival (kísérletszám, időkorlát; BR-61, BR-61a; pontosítás 0.24). Ha a lekérdezés így sem sikerül, az állapot nem változik,
/// és <c>ERRORS</c> sor készül.
/// </para>
/// <para>
/// A 6-os átminősítés a hibanapló alapján (BR-63) a T-1.11-ben (NY-03, NY-22): addig a nyers napló mentődik, az állapot
/// a DWH kódja. IO-mentes.
/// </para>
/// </remarks>
public sealed class StatuszLekerdezes : IStatuszLekerdezes
{
    /// <summary>A hibanapló <c>ERRORS</c> sorának <c>MSGDATA</c>-ja, ahogy a régi kliens írta.</summary>
    public const string HibanaploMsgData = "DWH hibalog";

    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IKuldesLogRepository _kuldesek;
    private readonly IDwhStatusz _dwh;
    private readonly IDwhHibanaploRepository _hibanaplok;
    private readonly IHibaNaplo _hibaNaplo;
    private readonly FeltoltesUjraprobalas _ujraprobalas;
    private readonly IAutomatikusEgyeztetes _egyeztetes;
    private readonly TimeProvider _ido;

    /// <summary>Létrehozza a státuszlekérdezést.</summary>
    /// <param name="kuldesek">A küldések (<c>KuldesLog</c>, állapotgép).</param>
    /// <param name="dwh">A DWH státusz- és hibanapló-lekérdezése.</param>
    /// <param name="hibanaplok">A <c>DwhHibanaplo</c> tár.</param>
    /// <param name="hibaNaplo">Az <c>ERRORS</c> hibanapló.</param>
    /// <param name="ujraprobalas">A kísérletek száma és időkorlátja (BR-60, BR-61a).</param>
    /// <param name="egyeztetes">Az automatikus egyeztetés a 203-as hibaüzenet alapján (FR-08, BR-58/3).</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    public StatuszLekerdezes(
        IKuldesLogRepository kuldesek,
        IDwhStatusz dwh,
        IDwhHibanaploRepository hibanaplok,
        IHibaNaplo hibaNaplo,
        FeltoltesUjraprobalas ujraprobalas,
        IAutomatikusEgyeztetes egyeztetes,
        TimeProvider ido)
    {
        ArgumentNullException.ThrowIfNull(kuldesek);
        ArgumentNullException.ThrowIfNull(dwh);
        ArgumentNullException.ThrowIfNull(hibanaplok);
        ArgumentNullException.ThrowIfNull(hibaNaplo);
        ArgumentNullException.ThrowIfNull(ujraprobalas);
        ArgumentNullException.ThrowIfNull(egyeztetes);
        ArgumentNullException.ThrowIfNull(ido);
        _kuldesek = kuldesek;
        _dwh = dwh;
        _hibanaplok = hibanaplok;
        _hibaNaplo = hibaNaplo;
        _ujraprobalas = ujraprobalas;
        _egyeztetes = egyeztetes;
        _ido = ido;
    }

    /// <summary>Függő-e a küldés: feltöltve, a DWH-státusz lekérdezhető (3, 0; FR-03, BR-51).</summary>
    public static bool FuggoE(int statusz) => statusz is Feltoltve or Feldolgozas;

    public async Task<IReadOnlyList<StatuszLekerdezesEredmeny>> FuggoketAsync(
        int? adatkorId,
        int kuldesFeladatId,
        CancellationToken cancellationToken)
    {
        var kuldesek = await _kuldesek.FeladatKuldesekAsync(adatkorId, cancellationToken).ConfigureAwait(false);
        var eredmenyek = new List<StatuszLekerdezesEredmeny>();
        foreach (var kuldes in kuldesek.Where(k => FuggoE(k.FolyamatStatuszId)).OrderBy(k => k.KuldesLogId))
        {
            eredmenyek.Add(await LekerdezAsync(kuldes, kuldesFeladatId, cancellationToken).ConfigureAwait(false));
        }

        return eredmenyek;
    }

    public async Task<StatuszLekerdezesEredmeny?> EgyetAsync(
        int kuldesLogId,
        int? adatkorId,
        int kuldesFeladatId,
        CancellationToken cancellationToken)
    {
        var kuldesek = await _kuldesek.FeladatKuldesekAsync(adatkorId, cancellationToken).ConfigureAwait(false);
        var kuldes = kuldesek.FirstOrDefault(k => k.KuldesLogId == kuldesLogId);
        return kuldes is not null && FuggoE(kuldes.FolyamatStatuszId)
            ? await LekerdezAsync(kuldes, kuldesFeladatId, cancellationToken).ConfigureAwait(false)
            : null;
    }

    /// <inheritdoc/>
    /// <exception cref="ArgumentException">A küldés nem függő (3, 0).</exception>
    public async Task<StatuszLekerdezesEredmeny> LekerdezAsync(
        FeladatKuldes kuldes,
        int kuldesFeladatId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(kuldes);
        var regi = kuldes.FolyamatStatuszId;
        if (!FuggoE(regi))
        {
            throw new ArgumentException($"Státusz csak függő (3, 0) küldésnél kérdezhető; a(z) {kuldes.KuldesLogId} állapota {regi}.", nameof(kuldes));
        }

        var adatkor = StatuszLekerdezesEredmeny.Kod(kuldes.AdatkorId);
        var documentId = kuldes.UzenetAzonosito;
        if (string.IsNullOrWhiteSpace(documentId))
        {
            return new(
                kuldes.KuldesLogId,
                adatkor,
                null,
                StatuszLekerdezesKimenet.NincsDokumentumAzonosito,
                regi,
                regi,
                "A küldésnek nincs DWH documentId-ja, a státusz nem kérdezhető le.");
        }

        var valasz = await ProbalAsync(
                t => _dwh.StatuszAsync(documentId, t),
                v => v is StatuszValasz.Sikertelen s ? s.Hiba : null,
                h => new StatuszValasz.Sikertelen(h),
                cancellationToken)
            .ConfigureAwait(false);
        if (valasz is StatuszValasz.Sikertelen sikertelen)
        {
            var uzenet = "A státuszlekérdezés sikertelen (BR-62): " + sikertelen.Hiba.Ok;
            await _hibaNaplo.RogzitAsync(new HibaBejegyzes(uzenet, uzenet, null, kuldes.KuldesLogId), cancellationToken).ConfigureAwait(false);
            return new(kuldes.KuldesLogId, adatkor, documentId, StatuszLekerdezesKimenet.NemSikerult, regi, regi, uzenet);
        }

        var szoveg = ((StatuszValasz.Megjott)valasz).Szoveg;
        var uj = DwhStatuszErtelmezes.Kod(szoveg);

        // A KuldesLogEsemeny.Uzenet hosszát az AllapotValtas.EsemenyUzenet vágja (8.2).
        var statuszUzenet = "DWH-státusz: " + (string.IsNullOrWhiteSpace(szoveg) ? "(üres)" : szoveg.Trim());

        // BR-53: azonos régi és új állapot (pl. ismét 0) nem váltás, eseményt nem ír.
        if (uj != regi)
        {
            await _kuldesek.AllapototValtAsync(
                    new AllapotValtas(kuldes.KuldesLogId, regi, uj, _ido.GetUtcNow(), ValtasForrasa.StatuszLekerdezes, statuszUzenet, kuldesFeladatId),
                    null,
                    cancellationToken)
                .ConfigureAwait(false);
        }

        if (FuggoE(uj))
        {
            return new(kuldes.KuldesLogId, adatkor, documentId, StatuszLekerdezesKimenet.Fuggo, regi, uj, statuszUzenet);
        }

        if (SikeresE(uj))
        {
            return new(kuldes.KuldesLogId, adatkor, documentId, StatuszLekerdezesKimenet.Lezarult, regi, uj, statuszUzenet);
        }

        // FR-04: hibás (nem 50/6) státusznál a hibanapló.
        var (naplo, naploUzenet, tartalom) = await HibanaploAsync(kuldes.KuldesLogId, documentId, cancellationToken).ConfigureAwait(false);

        // FR-08, BR-58/3: 203 vagy 210 esetén a 203-as hibaüzenet alapján automatikus egyeztetés (pontosítás 0.25). A
        // minta a hibanaplóban és a státuszszövegben is lehet; ha a napló nem jött le, és a státuszszövegben sincs, nincs
        // mi alapján dönteni.
        var szovegben = Hibauzenet203.Intervallum(szoveg) is not null;
        var egyeztetes = !AutomatikusEgyeztetes.KivaltoE(uj) || (naplo == HibanaploKimenet.NemSikerult && !szovegben)
            ? null
            : await _egyeztetes.HibanaplobolAsync(kuldes, uj, string.Join('\n', new[] { szoveg, tartalom }.OfType<string>()), kuldesFeladatId, cancellationToken)
                .ConfigureAwait(false);
        var uzenetEgyeztetessel = statuszUzenet + "; " + naploUzenet + (egyeztetes is null ? string.Empty : " " + egyeztetes.Uzenet);
        return new(
            kuldes.KuldesLogId,
            adatkor,
            documentId,
            StatuszLekerdezesKimenet.DwhHiba,
            regi,
            uj,
            uzenetEgyeztetessel,
            naplo,
            egyeztetes);
    }

    // FR-04, BR-60c, BR-63: a nyers napló mindig mentődik; az ERRORS sor a régi kliens formátumában.
    // A letöltött napló szövege az egyeztetéshez (BR-58/3); a feladat eredményébe és a naplóba nem kerül (NFR-30).
    private async Task<(HibanaploKimenet Kimenet, string Uzenet, string? Tartalom)> HibanaploAsync(
        int kuldesLogId,
        string documentId,
        CancellationToken cancellationToken)
    {
        var valasz = await ProbalAsync(
                t => _dwh.HibanaploAsync(documentId, t),
                v => v is HibanaploValasz.Sikertelen s ? s.Hiba : null,
                h => new HibanaploValasz.Sikertelen(h),
                cancellationToken)
            .ConfigureAwait(false);
        switch (valasz)
        {
            case HibanaploValasz.Megjott megjott:
                var tartalom = _utf8.GetString(megjott.Tartalom.Span);
                await _hibanaplok.MentAsync(kuldesLogId, megjott.Fajlnev, tartalom, cancellationToken).ConfigureAwait(false);
                await _hibaNaplo.RogzitAsync(
                        new HibaBejegyzes(HibanaploMsgData, megjott.Fajlnev + ": " + tartalom, null, kuldesLogId),
                        cancellationToken)
                    .ConfigureAwait(false);
                return (HibanaploKimenet.Mentve, $"a hibanapló letöltve ({megjott.Fajlnev}).", tartalom);

            case HibanaploValasz.NincsNaplo nincs:
                var uzenet = "A DWH-nál nincs hibanapló (BR-60c): " + nincs.Uzenet;
                await _hibaNaplo.RogzitAsync(new HibaBejegyzes(HibanaploMsgData, uzenet, null, kuldesLogId), cancellationToken).ConfigureAwait(false);
                return (
                    HibanaploKimenet.NincsNaplo,
                    "a DWH-nál nincs hibanapló (BR-60c); a hiba oka a DWH tájékoztató e-mailjéből vagy a DWH supporttól kérhető.",
                    null);

            case HibanaploValasz.Sikertelen sikertelen:
                var hiba = "A hibanapló letöltése sikertelen (FR-04): " + sikertelen.Hiba.Ok;
                await _hibaNaplo.RogzitAsync(new HibaBejegyzes(hiba, hiba, null, kuldesLogId), cancellationToken).ConfigureAwait(false);
                return (HibanaploKimenet.NemSikerult, "a hibanapló letöltése sikertelen: " + sikertelen.Hiba.Ok, null);

            default:
                throw new InvalidOperationException("Ismeretlen hibanapló-válasz: " + valasz.GetType().Name);
        }
    }

    // BR-60, BR-62: átmeneti hibára újrapróbálás min(2^n, 300) mp várakozással; a kísérlet időkorlátja (BR-61a) lejártát
    // időtúllépésnek (átmeneti) veszi. A végső hiba oka összegzi a kísérleteket.
    private async Task<T> ProbalAsync<T>(
        Func<CancellationToken, Task<T>> hivas,
        Func<T, DwhHivasHiba?> hibaja,
        Func<DwhHivasHiba, T> sikertelen,
        CancellationToken cancellationToken)
    {
        for (var kiserlet = 1; ; kiserlet++)
        {
            var eredmeny = await KiserelAsync(hivas, sikertelen, cancellationToken).ConfigureAwait(false);
            if (hibaja(eredmeny) is not { } hiba)
            {
                return eredmeny;
            }

            var atmeneti = HibaOsztalyozas.Osztalyoz(hiba.Jelleg, hiba.HttpStatusz) == HibaOsztaly.Atmeneti;
            if (!atmeneti || kiserlet >= _ujraprobalas.MaxProbalkozas)
            {
                return sikertelen(hiba with
                {
                    Ok = string.Create(CultureInfo.InvariantCulture, $"{kiserlet} kísérlet; az utolsó: {hiba.Ok}"),
                });
            }

            await Task.Delay(FeltoltesUjraprobalas.Varakozas(kiserlet), _ido, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<T> KiserelAsync<T>(
        Func<CancellationToken, Task<T>> hivas,
        Func<DwhHivasHiba, T> sikertelen,
        CancellationToken cancellationToken)
    {
        using var idokorlat = new CancellationTokenSource(_ujraprobalas.Idokorlat, _ido);
        using var osszekotott = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, idokorlat.Token);
        try
        {
            return await hivas(osszekotott.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (idokorlat.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return sikertelen(new DwhHivasHiba(
                HibaJelleg.Idotullepes,
                null,
                string.Create(CultureInfo.InvariantCulture, $"az időkorlát ({_ujraprobalas.Idokorlat.TotalSeconds:0} mp) lejárt")));
        }
    }
}

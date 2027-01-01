using System.Text;
using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Csomag;
using Iparker.Dwh.Core.Deperszonalizalas;
using Iparker.Dwh.Core.Eloellenorzes;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Formazas;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Lanc;
using Iparker.Dwh.Core.Levalogatas;
using Iparker.Dwh.Core.Statusz;
using static Iparker.Dwh.Core.Allapot.FolyamatStatusz;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Egy adatkör küldése (SPEC 9.4/3): időszak (BR-10) → <c>KuldesLog</c> 1 → leválogatás (BR-10a) → deperszonalizálás
/// (BR-50) → állományok és napló → előellenőrzés (FR-07) → tar.gz → checksum (BR-30) → <c>KuldesCsomag</c> → 2 →
/// <c>UploadDocument</c> → 3 / 60 / 903. Az állapotváltás a repón, az állapotgépen át megy (BR-52).
/// </summary>
/// <remarks>
/// <para>
/// Ez a küldés határa: a <c>KuldesLog</c> nem maradhat a feladat vége után 1-es állapotban, mert az a láncot a következő
/// indulásig blokkolná. Ezért az előkészítés bármely hibája 1 → 60, <c>ERRORS</c> sorral (BR-53d, BR-64); a feltöltés
/// váratlan hibája 2 → 901, mert nem tudható, elment-e a kérés (BR-55). Az állapotváltás hibája és a leállítás a
/// hívóhoz jut; a félbemaradt küldést az indulási ellenőrzés zárja le (BR-55).
/// </para>
/// <para>IO-mentes: a külső hívások a Core interfészein át mennek.</para>
/// </remarks>
public sealed class KuldesFolyamat
{
    private const string TarGzKiterjesztes = ".tar.gz";

    private static readonly UTF8Encoding _utf8 = new(encoderShouldEmitUTF8Identifier: false);

    private readonly IKuldesLogRepository _kuldesek;
    private readonly ILevalogato _levalogato;
    private readonly IDeperson _deperson;
    private readonly ITarGzIro _tarGzIro;
    private readonly ICsomagtar _csomagtar;
    private readonly IDwhFeltolto _feltolto;
    private readonly IHibaNaplo _hibaNaplo;
    private readonly IStatuszLekerdezes _statusz;
    private readonly KuldesBeallitasok _beallitasok;
    private readonly TimeProvider _ido;
    private readonly TimeZoneInfo _zona;

    /// <summary>Létrehozza a küldési folyamatot.</summary>
    /// <param name="kuldesek">A küldések (<c>KuldesLog</c>, állapotgép).</param>
    /// <param name="levalogato">A leválogatás.</param>
    /// <param name="deperson">A deperszonalizálás.</param>
    /// <param name="tarGzIro">A tar.gz író.</param>
    /// <param name="csomagtar">A csomagtár.</param>
    /// <param name="feltolto">A DWH feltöltés.</param>
    /// <param name="hibaNaplo">Az <c>ERRORS</c> hibanapló.</param>
    /// <param name="statusz">A függő küldés státuszlekérdezése (BR-51).</param>
    /// <param name="beallitasok">A metaadatok konfigurációs értékei.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    /// <param name="zona">Az üzleti időzóna (Europe/Budapest).</param>
    public KuldesFolyamat(
        IKuldesLogRepository kuldesek,
        ILevalogato levalogato,
        IDeperson deperson,
        ITarGzIro tarGzIro,
        ICsomagtar csomagtar,
        IDwhFeltolto feltolto,
        IHibaNaplo hibaNaplo,
        IStatuszLekerdezes statusz,
        KuldesBeallitasok beallitasok,
        TimeProvider ido,
        TimeZoneInfo zona)
    {
        ArgumentNullException.ThrowIfNull(kuldesek);
        ArgumentNullException.ThrowIfNull(levalogato);
        ArgumentNullException.ThrowIfNull(deperson);
        ArgumentNullException.ThrowIfNull(tarGzIro);
        ArgumentNullException.ThrowIfNull(csomagtar);
        ArgumentNullException.ThrowIfNull(feltolto);
        ArgumentNullException.ThrowIfNull(hibaNaplo);
        ArgumentNullException.ThrowIfNull(statusz);
        ArgumentNullException.ThrowIfNull(beallitasok);
        ArgumentNullException.ThrowIfNull(ido);
        ArgumentNullException.ThrowIfNull(zona);
        _kuldesek = kuldesek;
        _levalogato = levalogato;
        _deperson = deperson;
        _tarGzIro = tarGzIro;
        _csomagtar = csomagtar;
        _feltolto = feltolto;
        _hibaNaplo = hibaNaplo;
        _statusz = statusz;
        _beallitasok = beallitasok;
        _ido = ido;
        _zona = zona;
    }

    /// <summary>
    /// A napi küldés egy adatkörre (FR-01, FR-02): a feltételt a láncot módosító feladatok szabályával dönti el
    /// (<see cref="FeladatValidacio.KuldesElott"/>), és ha van küldendő időszak, küld. Függő (3, 0) küldésnél előbb egyszer
    /// lekérdezi a státuszt (BR-51). Függő (3, 0) küldésnél előbb egyszer\r
    /// lekérdezi a státuszt (BR-51).
    /// </summary>
    /// <param name="adatkor">Az adatkör.</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    public async Task<AdatkorKuldesEredmeny> NapiAsync(AdatkorLeiro adatkor, int kuldesFeladatId, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(adatkor);

        var tegnap = UzletiNap.Tegnap(_ido, _zona);
        var kuldesek = await _kuldesek.FeladatKuldesekAsync(adatkor.AdatkorId, cancellationToken).ConfigureAwait(false);
        var dontes = FeladatValidacio.KuldesElott(kuldesek, tegnap);

        // BR-51: ha a küldést csak feltöltött (3, 0) küldés akadályozza, a státuszt egyszer lekérdezi, és újra dönt; ha a
        // küldés ezzel lezárult, a napi küldés a szokásos módon folytatódik. A helyi (1, 2) küldést a BR-55 rendezi.
        IReadOnlyList<StatuszLekerdezesEredmeny>? statuszok = null;
        if (Okok(dontes).Contains(FeladatHibaOka.FolyamatbanLevoKuldes)
            && !kuldesek.Any(k => k.FolyamatStatuszId is Csomagelokeszites or KuldesInditasa))
        {
            var lista = new List<StatuszLekerdezesEredmeny>();
            foreach (var fuggo in kuldesek.Where(k => StatuszLekerdezes.FuggoE(k.FolyamatStatuszId)).OrderBy(k => k.KuldesLogId))
            {
                lista.Add(await _statusz.LekerdezAsync(fuggo, kuldesFeladatId, cancellationToken).ConfigureAwait(false));
            }

            statuszok = lista;
            kuldesek = await _kuldesek.FeladatKuldesekAsync(adatkor.AdatkorId, cancellationToken).ConfigureAwait(false);
            dontes = FeladatValidacio.KuldesElott(kuldesek, tegnap);
        }

        var eredmeny = await DontesSzerintAsync(adatkor, dontes, kuldesFeladatId, cancellationToken).ConfigureAwait(false);
        return statuszok is null ? eredmeny : eredmeny with { Statuszok = statuszok };
    }

    /// <summary>Elküldi az adatkör csomagját a megadott, már ellenőrzött időszakra (FR-01, FR-11).</summary>
    /// <param name="adatkor">Az adatkör.</param>
    /// <param name="idoszak">Az időszak (BR-10 szerint számolva; a vége legfeljebb tegnap, BR-15).</param>
    /// <param name="kuldesFeladatId">A végrehajtott feladat.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <exception cref="ArgumentException">Az időszak vége nem múlt nap (BR-15).</exception>
    public async Task<AdatkorKuldesEredmeny> KuldAsync(
        AdatkorLeiro adatkor,
        KuldesiIdoszak idoszak,
        int kuldesFeladatId,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(adatkor);
        if (!IdoszakSzabaly.IgMegengedett(idoszak.Ig, UzletiNap.Tegnap(_ido, _zona)))
        {
            throw new ArgumentException($"Az időszak vége ({idoszak.Ig:yyyy-MM-dd}) legfeljebb tegnap lehet (BR-15).", nameof(idoszak));
        }

        // BR-32, BR-22: az utolsó sikeres küldés checksumja; üres küldésnél az az előző nem üres küldésé.
        var utolsoSikeres = await _kuldesek.UtolsoSikeresAsync(adatkor.AdatkorId, cancellationToken).ConfigureAwait(false);
        var korabbiak = await _kuldesek.KorabbiSorszamokAsync(adatkor.AdatkorId, idoszak, cancellationToken).ConfigureAwait(false);
        var sorszam = CsomagVerzio.Kovetkezo(korabbiak);
        var fejresz = new FejreszErtekek(adatkor.Kod, idoszak.Tol, idoszak.Ig);
        var csomagNev = CsomagNev.Nev(fejresz, sorszam);
        var feladasAzonosito = Guid.NewGuid();

        var id = await _kuldesek.LetrehozAsync(
                new UjKuldesLog(adatkor.AdatkorId, idoszak, sorszam, feladasAzonosito, Fajlnev: csomagNev),
                kuldesFeladatId,
                cancellationToken)
            .ConfigureAwait(false);
        var kuldes = new Kuldes(adatkor, idoszak, kuldesFeladatId, id, csomagNev, feladasAzonosito);

        Elokeszitett csomag;
        try
        {
            csomag = await ElokeszitAsync(kuldes, fejresz, utolsoSikeres?.Checksum, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // A küldés határa: a KuldesLog nem maradhat 1-es állapotban (BR-55, osztály-megjegyzés).
        catch (Exception ex)
#pragma warning restore CA1031
        {
            var uzenet = "A csomag előkészítése sikertelen: " + BiztonsagosLeiras(ex);
            await LezarAsync(kuldes, Csomagelokeszites, SikertelenFeltoltes, uzenet, ex, cancellationToken).ConfigureAwait(false);
            return kuldes.Eredmeny(AdatkorKuldesKimenet.Sikertelen, uzenet, kivetel: ex);
        }

        if (csomag.Eloellenorzes is { Rendben: false } ell)
        {
            // FR-07, SPEC 0.22: 60, a DWH-kód csak az üzenetben; mezőérték nincs benne (NFR-30).
            var uzenet = "Az előellenőrzés hibát talált (FR-07): " + string.Join("; ", ell.Hibak.Select(h => h.Uzenet()));
            await LezarAsync(kuldes, Csomagelokeszites, SikertelenFeltoltes, uzenet, null, cancellationToken).ConfigureAwait(false);
            return kuldes.Eredmeny(AdatkorKuldesKimenet.Sikertelen, uzenet, csomag.Ures);
        }

        var feladas = _ido.GetUtcNow();
        await ValtAsync(
                kuldes,
                Csomagelokeszites,
                KuldesInditasa,
                csomag.Ures ? "Üres csomag (BR-21)." : null,
                new KuldesLogAdatok(FeladasIdopontja: feladas, Checksum: csomag.Checksum.KuldesLog, Ures: csomag.Ures),
                cancellationToken)
            .ConfigureAwait(false);

        var metaadat = FeltoltesMetaadat.Letrehoz(
            adatkor,
            csomagNev,
            _beallitasok,
            feladasAzonosito,
            UzletiNap.HelyiIdopont(feladas, _zona),
            idoszak,
            csomag.Checksum.Dwh);

        FeltoltesEredmeny feltoltes;
        try
        {
            // Üres csomagnál a tartalom null (BR-21). A null literál és a null tömb a byte[] → ReadOnlyMemory implicit
            // konverzióval üres memória lenne, ezért kifejezetten a nullable típus.
            var tartalom = csomag.TarGz is { } tar ? new ReadOnlyMemory<byte>(tar) : default(ReadOnlyMemory<byte>?);
            feltoltes = await _feltolto.FeltoltAsync(metaadat, tartalom, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
#pragma warning disable CA1031 // A küldés határa: nem tudható, elment-e a kérés, ezért 901 (BR-55, osztály-megjegyzés).
        catch (Exception ex)
#pragma warning restore CA1031
        {
            var uzenet = $"A feltöltés váratlan hibával megszakadt ({ex.GetType().Name}); nem tudható, megkapta-e a DWH (BR-55).";
            await LezarAsync(kuldes, KuldesInditasa, Megszakadt, uzenet, ex, cancellationToken).ConfigureAwait(false);
            return kuldes.Eredmeny(AdatkorKuldesKimenet.Megszakadt, uzenet, csomag.Ures, kivetel: ex);
        }

        return await FeltoltesUtanAsync(kuldes, csomag.Ures, feltoltes, cancellationToken).ConfigureAwait(false);
    }

    private static IReadOnlyList<FeladatHibaOka> Okok(FeladatValidacioEredmeny dontes) =>
        dontes is FeladatValidacioEredmeny.Ervenytelen e ? e.Okok : [];

    // A régi kliens fileName paramétere: a csomagnév kiterjesztés nélkül, az _n utótaggal.
    private static string CsomagMappa(string csomagNev) => csomagNev[..^TarGzKiterjesztes.Length];

    // Az üzenet a felületen és a KuldesLogEsemeny-ben is látszik: szövege csak a személyes adat nélküli, saját
    // kivételeknek van (BR-52d, NFR-30); a többinél csak a típus, a részletek az ERRORS-ban és a naplóban.
    private static string BiztonsagosLeiras(Exception ex) => ex switch
    {
        DepersonHibaException or MezoFormazasException => $"{ex.Message} ({ex.GetType().Name})",
        _ => $"váratlan hiba ({ex.GetType().Name}); a részletek az ERRORS táblában és a worker naplójában.",
    };

    private async Task<AdatkorKuldesEredmeny> DontesSzerintAsync(
        AdatkorLeiro adatkor,
        FeladatValidacioEredmeny dontes,
        int kuldesFeladatId,
        CancellationToken cancellationToken)
    {
        if (dontes is FeladatValidacioEredmeny.Ervenyes { Idoszak: { } idoszak })
        {
            return await KuldAsync(adatkor, idoszak, kuldesFeladatId, cancellationToken).ConfigureAwait(false);
        }

        var okok = Okok(dontes);
        if (okok.All(o => o is FeladatHibaOka.LancNaprakesz))
        {
            return new(adatkor.Kod, AdatkorKuldesKimenet.Naprakesz, "A lánc naprakész, nincs teendő (BR-10).");
        }

        // BR-51, FR-05: függő küldés mellett nincs új küldés; a státuszt az esti lekérdezés kérdezi le újra (FR-03).
        if (okok.Contains(FeladatHibaOka.FolyamatbanLevoKuldes)
            && okok.All(o => o is FeladatHibaOka.FolyamatbanLevoKuldes or FeladatHibaOka.LancNaprakesz))
        {
            return new(adatkor.Kod, AdatkorKuldesKimenet.FuggoMiattKihagyva, "Függő küldés miatt kihagyva (BR-51).", Okok: okok);
        }

        return new(
            adatkor.Kod,
            AdatkorKuldesKimenet.Blokkolt,
            "A küldés nem indítható: " + string.Join(", ", okok) + ".",
            Okok: okok);
    }

    private async Task<AdatkorKuldesEredmeny> FeltoltesUtanAsync(
        Kuldes kuldes,
        bool ures,
        FeltoltesEredmeny feltoltes,
        CancellationToken cancellationToken)
    {
        switch (feltoltes)
        {
            case FeltoltesEredmeny.Atvett atvett:
                await ValtAsync(
                        kuldes,
                        KuldesInditasa,
                        Feltoltve,
                        null,
                        new KuldesLogAdatok(UzenetAzonosito: atvett.DocumentId, VarakozasiIdo: atvett.VarhatoAllapotValtozasSec),
                        cancellationToken)
                    .ConfigureAwait(false);
                return kuldes.Eredmeny(
                    AdatkorKuldesKimenet.Feltoltve,
                    ures ? "Üres csomag feltöltve." : "Csomag feltöltve.",
                    ures,
                    atvett.DocumentId);

            case FeltoltesEredmeny.Elutasitva elutasitva:
                return await SikertelenAsync("A DWH elutasította a feltöltést (BR-60a): " + elutasitva.Ok).ConfigureAwait(false);

            case FeltoltesEredmeny.NemJutottEl nemJutottEl:
                return await SikertelenAsync("A feltöltés nem jutott el a DWH-ig (BR-61): " + nemJutottEl.Ok).ConfigureAwait(false);

            case FeltoltesEredmeny.Bizonytalan bizonytalan:
                var uzenet = "A feltöltés kimenetele bizonytalan, egyeztetés kell (BR-57): " + bizonytalan.Ok;
                await LezarAsync(kuldes, KuldesInditasa, Bizonytalan, uzenet, null, cancellationToken).ConfigureAwait(false);
                return kuldes.Eredmeny(AdatkorKuldesKimenet.Bizonytalan, uzenet, ures);

            // BR-60b (0.26): a GetDocumentStatusByFilename (NY-19, T-2.8) nélkül az állapot nem kérdezhető → 901, admin döntés.
            case FeltoltesEredmeny.MarLetezik { ElozoKiserletValaszNelkul: true } marLetezik:
                var megszakadt = "A csomag már létezik: valószínűleg az előző, válasz nélküli kísérletben megérkezett, "
                    + "az állapota nem kérdezhető; admin döntés kell (BR-60b, BR-55): " + marLetezik.Ok;
                await LezarAsync(kuldes, KuldesInditasa, Megszakadt, megszakadt, null, cancellationToken).ConfigureAwait(false);
                return kuldes.Eredmeny(AdatkorKuldesKimenet.MarLetezik, megszakadt, ures);

            // BR-60b (0.26): első válaszra a BR-14 sérült; a DWH elutasította → 60, a következő küldés új sorszámmal megy.
            case FeltoltesEredmeny.MarLetezik utkozes:
                var sikertelen = "A csomagnév már szerepel a DWH-ban, a BR-14 sérült (programhiba, BR-60b): " + utkozes.Ok;
                await LezarAsync(kuldes, KuldesInditasa, SikertelenFeltoltes, sikertelen, null, cancellationToken).ConfigureAwait(false);
                return kuldes.Eredmeny(AdatkorKuldesKimenet.CsomagnevUtkozes, sikertelen, ures);

            default:
                throw new ArgumentOutOfRangeException(nameof(feltoltes), feltoltes, "Ismeretlen feltöltési eredmény.");
        }

        async Task<AdatkorKuldesEredmeny> SikertelenAsync(string uzenet)
        {
            await LezarAsync(kuldes, KuldesInditasa, SikertelenFeltoltes, uzenet, null, cancellationToken).ConfigureAwait(false);
            return kuldes.Eredmeny(AdatkorKuldesKimenet.Sikertelen, uzenet, ures);
        }
    }

    // Leválogatás → deperszonalizálás → állományok és napló → előellenőrzés → tar.gz → checksum → csomagtár.
    private async Task<Elokeszitett> ElokeszitAsync(
        Kuldes kuldes,
        FejreszErtekek fejresz,
        string? elozoChecksum,
        CancellationToken cancellationToken)
    {
        var futasNapja = UzletiNap.Ma(_ido, _zona);
        var formazottak = new Dictionary<string, FormazottAllomany>(StringComparer.Ordinal);
        var tartalmak = new SortedDictionary<string, string>(StringComparer.Ordinal);
        foreach (var leiro in kuldes.Adatkor.Allomanyok)
        {
            var sorok = await _levalogato.LevalogatAsync(leiro, kuldes.Idoszak, cancellationToken).ConfigureAwait(false);
            var formazott = SorFormazo.Allomany(leiro, fejresz, sorok);
            var tartalom = formazott.Tartalom;

            // BR-50: csak a deperszonalizálandó, adatsort tartalmazó állomány megy a Depersonhoz (a csak fejlécet 2202-vel elutasítja).
            if (leiro.Deperszonalizalando && formazott.SorDb > 0)
            {
                tartalom = await _deperson.DeperszonalizalAsync(leiro, tartalom, CsomagMappa(kuldes.Csomagnev), futasNapja, cancellationToken)
                    .ConfigureAwait(false);
            }

            formazottak.Add(leiro.Nev, formazott);
            tartalmak.Add(AllomanyNev.Dat(fejresz, leiro.Nev), tartalom);
        }

        // BR-21, BR-22: üres csomagnál nincs tar.gz, a lánc nem lép.
        if (formazottak.Values.All(f => f.SorDb == 0))
        {
            return new Elokeszitett(Ures: true, TarGz: null, ChecksumLanc.Kuldes(elozoChecksum, null, lancUjrainditas: false), Eloellenorzes: null);
        }

        tartalmak.Add(AllomanyNev.Naplo(fejresz), NaploFormazo.Naplo(kuldes.Adatkor, fejresz, formazottak));
        var bajtok = tartalmak.ToDictionary(t => t.Key, t => (ReadOnlyMemory<byte>)_utf8.GetBytes(t.Value), StringComparer.Ordinal);

        var eloellenorzes = CsomagEloellenorzes.Ellenoriz(kuldes.Adatkor, fejresz, kuldes.Csomagnev, bajtok);
        if (!eloellenorzes.Rendben)
        {
            return new Elokeszitett(Ures: false, TarGz: null, default, eloellenorzes);
        }

        var tarGz = _tarGzIro.Ir([.. bajtok.OrderBy(b => b.Key, StringComparer.Ordinal).Select(b => new CsomagAllomany(b.Key, b.Value))], _ido.GetUtcNow());
        var checksum = ChecksumLanc.Kuldes(elozoChecksum, tarGz, lancUjrainditas: false);
        await _csomagtar.MentAsync(kuldes.KuldesLogId, kuldes.KuldesFeladatId, kuldes.Csomagnev, tarGz, cancellationToken).ConfigureAwait(false);
        return new Elokeszitett(Ures: false, tarGz, checksum, eloellenorzes);
    }

    private Task ValtAsync(Kuldes kuldes, int regi, int uj, string? uzenet, KuldesLogAdatok? mezok, CancellationToken cancellationToken) =>
        _kuldesek.AllapototValtAsync(
            new AllapotValtas(kuldes.KuldesLogId, regi, uj, _ido.GetUtcNow(), ValtasForrasa.Kuldes, uzenet, kuldes.KuldesFeladatId),
            mezok,
            cancellationToken);

    // Hibás lezárás: állapotváltás és ERRORS sor (BR-64). Az ERRORS a váltás után, hogy a naplóhiba ne hagyja a küldést nyitva.
    private async Task LezarAsync(Kuldes kuldes, int regi, int uj, string uzenet, Exception? kivetel, CancellationToken cancellationToken)
    {
        await ValtAsync(kuldes, regi, uj, uzenet, null, cancellationToken).ConfigureAwait(false);
        var bejegyzes = kivetel is null
            ? new HibaBejegyzes(uzenet, uzenet, null, kuldes.KuldesLogId)
            : HibaBejegyzes.Kivetelbol(uzenet, kivetel, kuldes.KuldesLogId);
        await _hibaNaplo.RogzitAsync(bejegyzes, cancellationToken).ConfigureAwait(false);
    }

    private sealed record Elokeszitett(bool Ures, byte[]? TarGz, KuldesChecksum Checksum, EloellenorzesEredmeny? Eloellenorzes);

    private sealed record Kuldes(
        AdatkorLeiro Adatkor,
        KuldesiIdoszak Idoszak,
        int KuldesFeladatId,
        int KuldesLogId,
        string Csomagnev,
        Guid FeladasAzonosito)
    {
        public AdatkorKuldesEredmeny Eredmeny(
            AdatkorKuldesKimenet kimenet,
            string uzenet,
            bool ures = false,
            string? documentId = null,
            Exception? kivetel = null) =>
            new(Adatkor.Kod, kimenet, uzenet, KuldesLogId, Csomagnev, ures, FeladasAzonosito, documentId, Kivetel: kivetel);
    }
}

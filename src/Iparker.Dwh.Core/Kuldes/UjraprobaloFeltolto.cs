using System.Globalization;
using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// A feltöltés újrapróbálása és időkorlátja (BR-57, BR-60, BR-61, BR-61a): az <see cref="IDwhFeltoltesKiserlet"/> köré
/// épülő <see cref="IDwhFeltolto"/>. Átmeneti hibára újrapróbál, min(2^n, 300) mp várakozással, minden kísérletnél
/// ugyanazzal a metaadattal (ugyanaz a <c>feladasAzonosito</c> és csomagnév). Az időkorlát kísérletenként itt érvényesül;
/// a lejárta válasz nélküli kísérlet, mert nem tudható, elment-e a kérés.
/// </summary>
/// <remarks>
/// A végső kimenet: ha bármelyik kísérletnél a kérés válasz nélkül maradt, <see cref="FeltoltesEredmeny.Bizonytalan"/>
/// (903), akkor is, ha egy későbbi kísérletet a DWH más faulttal elutasított. „A csomag már létezik.” faultra
/// <see cref="FeltoltesEredmeny.MarLetezik"/> (BR-60b), azzal, hogy előtte volt-e válasz nélküli kísérlet. Egyébként
/// <see cref="FeltoltesEredmeny.NemJutottEl"/> vagy <see cref="FeltoltesEredmeny.Elutasitva"/> (60). IO-mentes: a
/// várakozás a <see cref="TimeProvider"/>-en át.
/// </remarks>
public sealed class UjraprobaloFeltolto : IDwhFeltolto
{
    private readonly IDwhFeltoltesKiserlet _kiserlet;
    private readonly FeltoltesUjraprobalas _beallitasok;
    private readonly TimeProvider _ido;

    /// <summary>Létrehozza az újrapróbáló feltöltőt.</summary>
    /// <param name="kiserlet">Egy kísérlet végrehajtója.</param>
    /// <param name="beallitasok">A kísérletek száma és az időkorlát.</param>
    /// <param name="ido">Az idő forrása (NFR-20).</param>
    public UjraprobaloFeltolto(IDwhFeltoltesKiserlet kiserlet, FeltoltesUjraprobalas beallitasok, TimeProvider ido)
    {
        ArgumentNullException.ThrowIfNull(kiserlet);
        ArgumentNullException.ThrowIfNull(beallitasok);
        ArgumentNullException.ThrowIfNull(ido);
        _kiserlet = kiserlet;
        _beallitasok = beallitasok;
        _ido = ido;
    }

    public async Task<FeltoltesEredmeny> FeltoltAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(metaadat);

        var valaszNelkul = 0;
        var kiserletek = 0;
        FeltoltesKiserletEredmeny utolso;
        while (true)
        {
            if (kiserletek > 0)
            {
                await Task.Delay(FeltoltesUjraprobalas.Varakozas(kiserletek), _ido, cancellationToken).ConfigureAwait(false);
            }

            utolso = await KiserelAsync(metaadat, tartalom, cancellationToken).ConfigureAwait(false);
            kiserletek++;
            if (utolso is FeltoltesKiserletEredmeny.Atvett atvett)
            {
                return new FeltoltesEredmeny.Atvett(atvett.DocumentId, atvett.VarhatoAllapotValtozasSec);
            }

            if (utolso is FeltoltesKiserletEredmeny.ValaszNelkul)
            {
                valaszNelkul++;
            }

            if (!Atmeneti(utolso) || kiserletek >= _beallitasok.MaxProbalkozas)
            {
                break;
            }
        }

        var osszegzes = string.Create(
            CultureInfo.InvariantCulture,
            $"{kiserletek} kísérlet, ebből {valaszNelkul} válasz nélkül; az utolsó: {Ok(utolso)}");

        // BR-60b: a „már létezik” válasz nélküli kísérlet után is felismerendő (a 903 helyett 901, SPEC 0.26).
        if (utolso is FeltoltesKiserletEredmeny.Valaszolt { Jelleg: HibaJelleg.SoapUzletiFault } fault && DwhFault.CsomagMarLetezik(fault.Ok))
        {
            return new FeltoltesEredmeny.MarLetezik(osszegzes, ElozoKiserletValaszNelkul: valaszNelkul > 0);
        }

        // BR-57: válasz nélküli kísérlet után minden más kimenet bizonytalan.
        if (valaszNelkul > 0)
        {
            return new FeltoltesEredmeny.Bizonytalan(osszegzes);
        }

        return utolso is FeltoltesKiserletEredmeny.NemJutottEl
            ? new FeltoltesEredmeny.NemJutottEl(osszegzes)
            : new FeltoltesEredmeny.Elutasitva(osszegzes);
    }

    // BR-60: a válasz nélküli kísérlet mindig átmeneti; a többi a hibajelleg szerint.
    private static bool Atmeneti(FeltoltesKiserletEredmeny eredmeny) => eredmeny switch
    {
        FeltoltesKiserletEredmeny.ValaszNelkul => true,
        FeltoltesKiserletEredmeny.Valaszolt v => HibaOsztalyozas.Osztalyoz(v.Jelleg, v.HttpStatusz) == HibaOsztaly.Atmeneti,
        FeltoltesKiserletEredmeny.NemJutottEl n => HibaOsztalyozas.Osztalyoz(n.Jelleg) == HibaOsztaly.Atmeneti,
        _ => false,
    };

    private static string Ok(FeltoltesKiserletEredmeny eredmeny) => eredmeny switch
    {
        FeltoltesKiserletEredmeny.Valaszolt { HttpStatusz: { } statusz } v => string.Create(CultureInfo.InvariantCulture, $"HTTP {statusz}: {v.Ok}"),
        FeltoltesKiserletEredmeny.Valaszolt v => v.Ok,
        FeltoltesKiserletEredmeny.NemJutottEl n => n.Ok,
        FeltoltesKiserletEredmeny.ValaszNelkul n => n.Ok,
        _ => eredmeny.ToString(),
    };

    // BR-61a: a kísérlet időkorlátja; a lejárta (a leállítástól eltérően) válasz nélküli kísérlet.
    private async Task<FeltoltesKiserletEredmeny> KiserelAsync(
        FeltoltesMetaadat metaadat,
        ReadOnlyMemory<byte>? tartalom,
        CancellationToken cancellationToken)
    {
        using var idokorlat = new CancellationTokenSource(_beallitasok.Idokorlat, _ido);
        using var osszekotott = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, idokorlat.Token);
        try
        {
            return await _kiserlet.KiserelAsync(metaadat, tartalom, osszekotott.Token).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (idokorlat.IsCancellationRequested && !cancellationToken.IsCancellationRequested)
        {
            return new FeltoltesKiserletEredmeny.ValaszNelkul(string.Create(
                CultureInfo.InvariantCulture,
                $"az időkorlát ({_beallitasok.Idokorlat.TotalSeconds:0} mp) lejárt"));
        }
    }
}

using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Idoszak;
using Iparker.Dwh.Core.Lanc;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Az <c>UploadDocumentMetaData</c> kitöltése (SPEC 7.1), típusos értékekkel; a szöveges formázás
/// (<c>yyyy-MM-ddTHH:mm:ss</c>, <c>yyyy-MM-dd</c>) a SOAP kliensé (T-2.5). Az értékek a régi kliensével azonosak.
/// </summary>
public sealed record FeltoltesMetaadat
{
    /// <summary>A <c>szakrendszer</c>.</summary>
    public const string Szakrendszer = "IPARKER";

    /// <summary>A <c>gyakorisag</c>.</summary>
    public const string Gyakorisag = "NAPI";

    /// <summary>A <c>forras</c>.</summary>
    public const string Forras = "lokalis";

    private FeltoltesMetaadat(
        string fajlNev,
        KuldesBeallitasok beallitasok,
        string adatkorAzon,
        Guid feladasAzonosito,
        DateTime feladasIdopontja,
        KuldesiIdoszak idoszak,
        string? checksum)
    {
        FajlNev = fajlNev;
        PirCode = beallitasok.Pir;
        Felado = beallitasok.Felado;
        AdatkorAzon = adatkorAzon;
        FajlVerzio = beallitasok.FajlVerzio;
        DeperszonVerzio = beallitasok.DeperszonVerzio;
        FeladasAzonosito = feladasAzonosito;
        FeladasIdopontja = feladasIdopontja;
        LevalogatasIdopontja = feladasIdopontja;
        IdoszakTol = idoszak.Tol;
        IdoszakIg = idoszak.Ig;
        Checksum = checksum;
    }

    /// <summary>A <c>fajlNev</c>: a csomagnév (BR-05).</summary>
    public string FajlNev { get; }

    /// <summary>A <c>pirCode</c>.</summary>
    public string PirCode { get; }

    /// <summary>A <c>felado</c>.</summary>
    public string Felado { get; }

    /// <summary>Az <c>adatkorAzon</c>: <c>SZALLAS</c> / <c>UZLET</c>.</summary>
    public string AdatkorAzon { get; }

    /// <summary>A <c>fajlVerzio</c> (konfiguráció).</summary>
    public string FajlVerzio { get; }

    /// <summary>A <c>deperszonVerzio</c> (konfiguráció, BR-54d).</summary>
    public string DeperszonVerzio { get; }

    /// <summary>A <c>feladasAzonosito</c> (<c>KuldesLog.FeladasAzonosito</c>); az <c>x-request-id</c> fejléc is ez.</summary>
    public Guid FeladasAzonosito { get; }

    /// <summary>A <c>feladasIdopontja</c>: a feltöltés időpontja, Europe/Budapest helyi idő.</summary>
    public DateTime FeladasIdopontja { get; }

    /// <summary>A <c>levalogatsIdopontja</c> (WSDL-név): a feltöltés időpontja, mint a régi kliensben.</summary>
    public DateTime LevalogatasIdopontja { get; }

    /// <summary>Az <c>idoszakTol</c>.</summary>
    public DateOnly IdoszakTol { get; }

    /// <summary>Az <c>idoszakIg</c>.</summary>
    public DateOnly IdoszakIg { get; }

    /// <summary>Az <c>ures</c>: <see langword="true"/>, ha nincs <see cref="Checksum"/> (BR-21).</summary>
    public bool Ures => Checksum is null;

    /// <summary>A <c>checksum</c> (BR-30); üres csomagnál <see langword="null"/> (BR-21).</summary>
    public string? Checksum { get; }

    /// <summary>Összeállítja a metaadatokat.</summary>
    /// <param name="adatkor">Az adatkör.</param>
    /// <param name="fajlNev">A csomagnév (BR-05).</param>
    /// <param name="beallitasok">A konfigurációs értékek.</param>
    /// <param name="feladasAzonosito">A küldés <c>FeladasAzonosito</c>-ja.</param>
    /// <param name="feladasIdopontja">A feltöltés időpontja, helyi idő.</param>
    /// <param name="idoszak">Az időszak.</param>
    /// <param name="checksum">A DWH-nak küldött checksum (<see cref="KuldesChecksum.Dwh"/>); üres csomagnál <see langword="null"/>.</param>
    /// <exception cref="ArgumentException">A leválogatás időpontja korábbi az időszak végénél (7.1, BR-15).</exception>
    public static FeltoltesMetaadat Letrehoz(
        AdatkorLeiro adatkor,
        string fajlNev,
        KuldesBeallitasok beallitasok,
        Guid feladasAzonosito,
        DateTime feladasIdopontja,
        KuldesiIdoszak idoszak,
        string? checksum)
    {
        ArgumentNullException.ThrowIfNull(adatkor);
        ArgumentException.ThrowIfNullOrWhiteSpace(fajlNev);
        ArgumentNullException.ThrowIfNull(beallitasok);

        // 7.1: a leválogatás időpontja nem lehet korábbi az idoszakIg-nél; az időszak vége után, éjfél után fut (BR-15).
        if (DateOnly.FromDateTime(feladasIdopontja) <= idoszak.Ig)
        {
            throw new ArgumentException(
                $"A feltöltés időpontja ({feladasIdopontja:yyyy-MM-dd}) nem lehet az időszak vége ({idoszak.Ig:yyyy-MM-dd}) előtt vagy napján (BR-15).",
                nameof(feladasIdopontja));
        }

        return new FeltoltesMetaadat(
            fajlNev,
            beallitasok,
            adatkor.Kod.ToUpperInvariant(),
            feladasAzonosito,
            feladasIdopontja,
            idoszak,
            checksum);
    }
}

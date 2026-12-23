using System.Globalization;
using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// Az állományok első öt oszlopának értéke egy csomagban:
/// <c>iparker|&lt;adatkör&gt;|735638|&lt;tol&gt;|&lt;ig&gt;</c> (6.1).
/// </summary>
public sealed record FejreszErtekek
{
    /// <summary>A <c>szr_azon</c> értéke: a szakrendszer azonosítója.</summary>
    public const string SzakrendszerAzonosito = "iparker";

    /// <summary>A <c>csomag_pir_azon</c> értéke: a feladó PIR-azonosítója.</summary>
    public const string CsomagPirAzonosito = "735638";

    /// <summary>Létrehozza és ellenőrzi az értékeket.</summary>
    /// <param name="adatkorKod">Az adatkör kódja (<c>szallas</c>, <c>uzlet</c>).</param>
    /// <param name="tol">Az időszak első napja.</param>
    /// <param name="ig">Az időszak utolsó napja; nem lehet korábbi a <paramref name="tol"/>-nál (BR-10).</param>
    public FejreszErtekek(string adatkorKod, DateOnly tol, DateOnly ig)
    {
        ArgumentNullException.ThrowIfNull(adatkorKod);

        if (!AllomanyLeiro.ErvenyesNev(adatkorKod))
        {
            throw new ArgumentException($"Érvénytelen adatkörkód: '{adatkorKod}' (BR-06a).", nameof(adatkorKod));
        }

        if (tol > ig)
        {
            throw new ArgumentException($"Az időszak eleje ({tol:yyyy-MM-dd}) későbbi a végénél ({ig:yyyy-MM-dd}).", nameof(tol));
        }

        AdatkorKod = adatkorKod;
        Tol = tol;
        Ig = ig;
    }

    public string AdatkorKod { get; }

    public DateOnly Tol { get; }

    public DateOnly Ig { get; }

    /// <summary>Az első öt oszlop egyikének szöveges értéke; a dátum <c>yyyy-MM-dd</c> (BR-08).</summary>
    public string Ertek(FejreszMezo mezo) => mezo switch
    {
        FejreszMezo.SzakrendszerAzonosito => SzakrendszerAzonosito,
        FejreszMezo.AdatkorAzonosito => AdatkorKod,
        FejreszMezo.CsomagPirAzonosito => CsomagPirAzonosito,
        FejreszMezo.IdoszakTol => Tol.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        FejreszMezo.IdoszakIg => Ig.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
        _ => throw new ArgumentOutOfRangeException(nameof(mezo), mezo, "Ismeretlen fejrész-mező."),
    };
}

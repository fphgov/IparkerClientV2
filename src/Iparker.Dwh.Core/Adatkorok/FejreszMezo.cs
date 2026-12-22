namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>Az első öt oszlop: <c>szr_azon|ak_azon|csomag_pir_azon|idoszak_tol|idoszak_ig</c> (6.1).</summary>
public enum FejreszMezo
{
    /// <summary><c>szr_azon</c> = <c>iparker</c>.</summary>
    SzakrendszerAzonosito,

    /// <summary><c>ak_azon</c> = az adatkör kódja.</summary>
    AdatkorAzonosito,

    /// <summary><c>csomag_pir_azon</c> = <c>735638</c>.</summary>
    CsomagPirAzonosito,

    /// <summary><c>idoszak_tol</c>.</summary>
    IdoszakTol,

    /// <summary><c>idoszak_ig</c>.</summary>
    IdoszakIg,
}

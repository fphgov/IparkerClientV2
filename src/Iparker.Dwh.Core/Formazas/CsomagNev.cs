using System.Globalization;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// A csomag (tar.gz) neve (BR-05):
/// <c>iparker_&lt;adatkör&gt;_735638_735638_&lt;tol&gt;_&lt;ig&gt;[_&lt;n&gt;].tar.gz</c>. Ez megy a DWH-nak
/// <c>fajlNev</c>-ként, és ez kerül a <c>KuldesLog.Fajlnev</c>-be. A <c>test_</c> előtagot a DWH elutasítja,
/// ezért nincs (SPEC 4).
/// </summary>
public static class CsomagNev
{
    /// <summary>A csomag neve; a <c>_n</c> utótag csak <paramref name="kuldesSorszama"/> &gt; 0 esetén szerepel (BR-05).</summary>
    /// <param name="fejresz">A csomag adatköre és időszaka.</param>
    /// <param name="kuldesSorszama">A csomagverzió (BR-14, <see cref="CsomagVerzio"/>); 0 az első küldés.</param>
    public static string Nev(FejreszErtekek fejresz, int kuldesSorszama)
    {
        ArgumentNullException.ThrowIfNull(fejresz);
        ArgumentOutOfRangeException.ThrowIfNegative(kuldesSorszama);

        var alap = string.Join(
            '_',
            FejreszErtekek.SzakrendszerAzonosito,
            fejresz.AdatkorKod,
            FejreszErtekek.CsomagPirAzonosito,
            FejreszErtekek.CsomagPirAzonosito,
            AllomanyNev.Datum(fejresz.Tol),
            AllomanyNev.Datum(fejresz.Ig));

        var utotag = kuldesSorszama > 0 ? "_" + kuldesSorszama.ToString(CultureInfo.InvariantCulture) : string.Empty;
        return alap + utotag + ".tar.gz";
    }
}

using System.Globalization;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// A csomagbeli állományok neve (BR-06):
/// <c>iparker_&lt;adatkör&gt;_735638_&lt;állomány&gt;_735638_&lt;tol&gt;_&lt;ig&gt;</c>, a dátumok
/// <c>yyyyMMdd</c> alakban. Az állománynevek nem kapják meg a csomagverzió <c>_n</c> utótagját.
/// </summary>
public static class AllomanyNev
{
    /// <summary>Az állomány neve kiterjesztés nélkül; ez kerül a napló <c>fajlnev</c> mezőjébe is (BR-09).</summary>
    /// <param name="fejresz">A csomag adatköre és időszaka.</param>
    /// <param name="allomany">Az állomány azonosítója (pl. <c>szhely</c>, <c>naplo</c>).</param>
    public static string Alapnev(FejreszErtekek fejresz, string allomany)
    {
        ArgumentNullException.ThrowIfNull(fejresz);
        ArgumentNullException.ThrowIfNull(allomany);

        return string.Join(
            '_',
            FejreszErtekek.SzakrendszerAzonosito,
            fejresz.AdatkorKod,
            FejreszErtekek.CsomagPirAzonosito,
            allomany,
            FejreszErtekek.CsomagPirAzonosito,
            Datum(fejresz.Tol),
            Datum(fejresz.Ig));
    }

    private static string Datum(DateOnly datum) => datum.ToString("yyyyMMdd", CultureInfo.InvariantCulture);
}

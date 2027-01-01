namespace Iparker.Dwh.Core.Statusz;

/// <summary>
/// A DWH státusz- és hibanapló-lekérdezése (SPEC 7.1: <c>GetDocumentStatus</c>, <c>GetDocumentErrorLog</c>), egyetlen
/// kísérlet, újrapróbálás nélkül: a <see cref="StatuszLekerdezes"/> próbálja újra (BR-62). A megvalósítás a SOAP kliens
/// (T-2.5); az <c>x-request-id</c> fejléc a <c>documentId</c> (7.1).
/// </summary>
/// <remarks>
/// A hálózati és a DWH-oldali hibát eredményként adja vissza, a kivételből a <see cref="Hibakezeles.HibaJelleg"/>-et a
/// megvalósítás képezi (BR-60); a „Nem tartozik hiba log …” faultot <see cref="HibanaploValasz.NincsNaplo"/>-ként
/// (BR-60c). Kivétel csak programhiba; a megszakítást (az időkorlát is ez) továbbengedi.
/// </remarks>
public interface IDwhStatusz
{
    /// <summary>A küldés DWH-státusza.</summary>
    /// <param name="documentId">A DWH <c>documentId</c>-ja (<c>KuldesLog.UzenetAzonosito</c>).</param>
    /// <param name="cancellationToken">Megszakítás: a leállítás vagy a kísérlet időkorlátja.</param>
    Task<StatuszValasz> StatuszAsync(string documentId, CancellationToken cancellationToken);

    /// <summary>A küldés DWH-hibanaplója.</summary>
    /// <param name="documentId">A DWH <c>documentId</c>-ja.</param>
    /// <param name="cancellationToken">Megszakítás: a leállítás vagy a kísérlet időkorlátja.</param>
    Task<HibanaploValasz> HibanaploAsync(string documentId, CancellationToken cancellationToken);
}

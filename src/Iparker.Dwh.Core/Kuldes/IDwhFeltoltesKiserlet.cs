namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Egyetlen <c>UploadDocument</c> kísérlet (SPEC 7.1), újrapróbálás és saját időkorlát nélkül: az
/// <see cref="UjraprobaloFeltolto"/> hívja (BR-61, BR-61a). A megvalósítás a SOAP kliens (T-2.5).
/// </summary>
/// <remarks>
/// A hálózati és a DWH-oldali hibát eredményként adja vissza, a kivételből a <see cref="Hibakezeles.HibaJelleg"/>-et a
/// megvalósítás képezi (BR-60). Üzleti SOAP faultnál (<see cref="Hibakezeles.HibaJelleg.SoapUzletiFault"/>) az
/// <see cref="FeltoltesKiserletEredmeny.Valaszolt.Ok"/> a fault szövege változatlanul, mert a felismerés abból történik
/// (<see cref="Hibakezeles.DwhFault"/>, BR-60a, BR-60b). Kivétel csak programhiba; a megszakítást (az időkorlát is ez)
/// továbbengedi.
/// </remarks>
public interface IDwhFeltoltesKiserlet
{
    /// <summary>Egy feltöltési kísérlet.</summary>
    /// <param name="metaadat">A metaadatok; minden kísérletnél ugyanaz (BR-61, NY-05).</param>
    /// <param name="tartalom">A tar.gz bájtjai; üres csomagnál <see langword="null"/> (BR-21).</param>
    /// <param name="cancellationToken">Megszakítás: a leállítás vagy a kísérlet időkorlátja.</param>
    Task<FeltoltesKiserletEredmeny> KiserelAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken);
}

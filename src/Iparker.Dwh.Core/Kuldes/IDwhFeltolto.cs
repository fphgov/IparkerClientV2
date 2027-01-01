namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// A DWH <c>UploadDocument</c> művelete (SPEC 7.1). A megvalósítás a SOAP kliens (T-2.5); az újrapróbálás (BR-61) és az
/// időkorlát (BR-61a) a megvalósítás dolga (T-3.7).
/// </summary>
/// <remarks>
/// A hálózati és a DWH-oldali hibát a megvalósítás nem kivételként, hanem <see cref="FeltoltesEredmeny"/>-ként adja
/// vissza: a hívó csak így tudja megkülönböztetni az el sem jutott kérést (60) a válasz nélkül maradttól (903, BR-57).
/// A kivétel programhibát jelez; a hívó ilyenkor nem tudja, elment-e a kérés, és a küldést megszakadtnak (901) jelöli.
/// </remarks>
public interface IDwhFeltolto
{
    /// <summary>Feltölti a csomagot.</summary>
    /// <param name="metaadat">A metaadatok (7.1).</param>
    /// <param name="tartalom">A tar.gz bájtjai; üres csomagnál <see langword="null"/> (BR-21).</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>A feltöltés kimenete.</returns>
    Task<FeltoltesEredmeny> FeltoltAsync(FeltoltesMetaadat metaadat, ReadOnlyMemory<byte>? tartalom, CancellationToken cancellationToken);
}

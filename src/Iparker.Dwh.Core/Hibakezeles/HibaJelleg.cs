namespace Iparker.Dwh.Core.Hibakezeles;

/// <summary>
/// Egy külső hívás (DWH, Deperson) megfigyelt hibájának jellege (BR-60). A Core IO-mentes, ezért kivételtípust nem
/// ismer: a kivételt az Infrastructure képezi le erre, a besorolás (<see cref="HibaOsztalyozas"/>) itt történik.
/// </summary>
public enum HibaJelleg
{
    /// <summary>Időtúllépés.</summary>
    Idotullepes,

    /// <summary>Hálózati hiba (DNS, kapcsolódás, kapcsolatbontás).</summary>
    HalozatiHiba,

    /// <summary>Sikertelen HTTP-válasz; a státuszkód külön paraméter.</summary>
    HttpStatusz,

    /// <summary><c>CommunicationException</c> jellegű SOAP-hiba (a kommunikáció szakadt meg, nem üzleti fault).</summary>
    SoapKommunikacio,

    /// <summary>SOAP fault üzleti hibával (pl. <c>UploadDocumentFault</c>, BR-60a).</summary>
    SoapUzletiFault,

    /// <summary>Hitelesítési hiba (token, tanúsítvány).</summary>
    Hitelesites,

    /// <summary>Egyéb, a fentiekbe nem sorolható hiba.</summary>
    Egyeb,
}

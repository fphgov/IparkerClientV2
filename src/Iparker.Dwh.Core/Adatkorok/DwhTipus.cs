namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// Egy oszlop DWH-adattípusa az üzleti specifikáció „Állományok” füle szerint (Adattípus és Formátum
/// oszlop). Ebből választja ki a formázó a kimeneti alakot (BR-08); a spec-teszt összeveti (15.2).
/// </summary>
public enum DwhTipus
{
    /// <summary>„Azonosító”: szám vagy kód, invariáns kultúrával.</summary>
    Azonosito,

    /// <summary>„Karakteres”, formátum nélkül.</summary>
    Karakteres,

    /// <summary>„Karakteres”, <c>HH24:MM</c> formátummal.</summary>
    Ido,

    /// <summary>„Dátum”, <c>YYYY-MM-DD</c> formátummal.</summary>
    Datum,

    /// <summary>„Dátum”, <c>YYYY</c> formátummal.</summary>
    Ev,

    /// <summary>„Boolean”: <c>1</c> / <c>0</c>.</summary>
    Logikai,

    /// <summary>„Numerikus”.</summary>
    Numerikus,
}

namespace Iparker.Dwh.Core.Deperszonalizalas;

/// <summary>A Deperson-hívás hibájának oka (BR-53d, R-03).</summary>
public enum DepersonHibaOka
{
    /// <summary>Nem 2xx HTTP-válasz.</summary>
    HttpStatusz,

    /// <summary>A válasz <c>ErrorCode</c>-ot tartalmaz (a Deperson formai hibája).</summary>
    ErrorCode,

    /// <summary>A válasz fejlécsora eltér a kért állományétól.</summary>
    FejlecElteres,

    /// <summary>A válasz adatsorainak száma eltér a kért állományétól.</summary>
    SorszamElteres,

    /// <summary>A válasz belsejében <c>\r</c> van (a DWH 28-as hibával utasítaná el, BR-07).</summary>
    Sorveg,

    /// <summary>A hívás nem fejeződött be az időkorláton belül.</summary>
    Idotullepes,

    /// <summary>Hálózati hiba (DNS, kapcsolódás, kapcsolatbontás).</summary>
    HalozatiHiba,
}

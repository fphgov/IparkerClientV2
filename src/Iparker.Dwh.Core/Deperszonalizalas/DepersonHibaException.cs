using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Deperszonalizalas;

/// <summary>
/// A Deperson hibája: a teljes küldés megszakad, csomag nem készül (BR-53d). Az üzenet és a tulajdonságok
/// állománytartalmat és mezőértéket nem tartalmaznak (BR-52d, NFR-11), csak az okot, a státuszt és az <c>ErrorCode</c>
/// értékét.
/// </summary>
public sealed class DepersonHibaException : Exception
{
    public DepersonHibaException()
    {
    }

    public DepersonHibaException(string message)
        : base(message)
    {
    }

    public DepersonHibaException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Létrehozza a kivételt.</summary>
    /// <param name="oka">A hiba oka.</param>
    /// <param name="allomany">Az állomány azonosítója (pl. <c>szhely</c>).</param>
    /// <param name="message">Az üzenet; adatot nem tartalmazhat.</param>
    /// <param name="httpStatusz">A HTTP-státuszkód, ha volt válasz.</param>
    /// <param name="errorCode">A válaszból kinyert <c>ErrorCode</c> érték, ha volt.</param>
    /// <param name="innerException">A kiváltó kivétel (hálózati hiba, időtúllépés).</param>
    public DepersonHibaException(
        DepersonHibaOka oka,
        string allomany,
        string message,
        int? httpStatusz = null,
        string? errorCode = null,
        Exception? innerException = null)
        : base(message, innerException)
    {
        Oka = oka;
        Allomany = allomany;
        HttpStatusz = httpStatusz;
        ErrorCode = errorCode;
    }

    /// <summary>A hiba oka.</summary>
    public DepersonHibaOka? Oka { get; }

    /// <summary>Az állomány azonosítója.</summary>
    public string? Allomany { get; }

    /// <summary>A HTTP-státuszkód, ha volt válasz.</summary>
    public int? HttpStatusz { get; }

    /// <summary>A válaszból kinyert <c>ErrorCode</c> érték, ha volt és kinyerhető.</summary>
    public string? ErrorCode { get; }

    /// <summary>
    /// A hiba jellege a BR-60 szerinti osztályozáshoz: időtúllépés és hálózati hiba átmeneti, a nem 2xx válasz a
    /// státuszkód szerint, a válasz tartalmi hibája (<c>ErrorCode</c>, fejléc, sorszám, sorvég) nem átmeneti.
    /// </summary>
    public HibaJelleg Jelleg => Oka switch
    {
        DepersonHibaOka.Idotullepes => HibaJelleg.Idotullepes,
        DepersonHibaOka.HalozatiHiba => HibaJelleg.HalozatiHiba,
        DepersonHibaOka.HttpStatusz when HttpStatusz is >= 400 and <= 599 => HibaJelleg.HttpStatusz,
        _ => HibaJelleg.Egyeb,
    };
}

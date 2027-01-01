namespace Iparker.Dwh.Core.Zarolas;

/// <summary>
/// A küldési zár kérése nem várakozás miatt bukott el (BR-70): az <c>sp_getapplock</c> -2 (megszakítva), -3 (holtpont)
/// vagy -999 (paraméter- vagy egyéb hiba) kóddal tért vissza. A foglalt zár nem hiba, azt <see langword="null"/> jelzi.
/// </summary>
public sealed class KuldesiZarHibaException : InvalidOperationException
{
    public KuldesiZarHibaException()
    {
    }

    public KuldesiZarHibaException(string message)
        : base(message)
    {
    }

    public KuldesiZarHibaException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Létrehozza a kivételt az <c>sp_getapplock</c> visszatérési kódjával.</summary>
    public KuldesiZarHibaException(int kod)
        : base($"A küldési zár ({KuldesiZar.Eroforras}) nem szerezhető meg: {KodSzoveg(kod)} (kód: {kod}).")
    {
        Kod = kod;
    }

    /// <summary>Az <c>sp_getapplock</c> visszatérési kódja.</summary>
    public int? Kod { get; }

    /// <summary>A hiba átmeneti-e: holtpontnál a kérés megismételhető, a többi esetben nem (BR-60).</summary>
    public bool Atmeneti => Kod == -3;

    private static string KodSzoveg(int kod) => kod switch
    {
        -2 => "a kérést megszakították",
        -3 => "holtpont áldozata lett",
        -999 => "paraméter- vagy egyéb hiba",
        _ => "ismeretlen kód",
    };
}

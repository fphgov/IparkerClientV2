namespace Iparker.Dwh.Core.Statusz;

/// <summary>Egy <c>GetDocumentStatus</c> kísérlet kimenete (SPEC 7.1).</summary>
public abstract record StatuszValasz
{
    private StatuszValasz()
    {
    }

    /// <summary>A DWH válaszolt.</summary>
    /// <param name="Szoveg">A nyers <c>status</c> szöveg, formátuma <c>"&lt;kód&gt;[: szöveg]"</c>.</param>
    public sealed record Megjott(string? Szoveg) : StatuszValasz;

    /// <summary>A lekérdezés nem sikerült.</summary>
    /// <param name="Hiba">A hiba.</param>
    public sealed record Sikertelen(DwhHivasHiba Hiba) : StatuszValasz;
}

namespace Iparker.Dwh.Core.Statusz;

/// <summary>Egy <c>GetDocumentErrorLog</c> kísérlet kimenete (SPEC 7.1, FR-04).</summary>
public abstract record HibanaploValasz
{
    private HibanaploValasz()
    {
    }

    /// <summary>A DWH visszaadta a hibanaplót.</summary>
    /// <param name="Fajlnev">A <c>fileName</c>.</param>
    /// <param name="Tartalom">A <c>fileContent</c> bájtjai (CSV-szerű szöveg).</param>
    public sealed record Megjott(string Fajlnev, ReadOnlyMemory<byte> Tartalom) : HibanaploValasz;

    /// <summary>„Nem tartozik hiba log …” fault: a küldéshez nincs hibanapló (BR-60c). Nem hiba.</summary>
    /// <param name="Uzenet">A fault szövege.</param>
    public sealed record NincsNaplo(string Uzenet) : HibanaploValasz;

    /// <summary>A lekérdezés nem sikerült.</summary>
    /// <param name="Hiba">A hiba.</param>
    public sealed record Sikertelen(DwhHivasHiba Hiba) : HibanaploValasz;
}

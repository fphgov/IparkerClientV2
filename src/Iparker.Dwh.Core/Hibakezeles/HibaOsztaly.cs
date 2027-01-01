namespace Iparker.Dwh.Core.Hibakezeles;

/// <summary>
/// A hiba osztálya az újrapróbálás szempontjából (BR-60).
/// </summary>
public enum HibaOsztaly
{
    /// <summary>Átmeneti: a hívás újrapróbálható (BR-61, BR-62).</summary>
    Atmeneti,

    /// <summary>Nem átmeneti: újrapróbálás nincs, a hiba a küldés kimenetele.</summary>
    NemAtmeneti,
}

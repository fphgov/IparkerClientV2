namespace Iparker.Dwh.Core.Allapot;

/// <summary>
/// A <see cref="FolyamatStatusz"/> kódjainak osztálya (SPEC 6.9, „Osztály” oszlop).
/// </summary>
public enum StatuszOsztaly
{
    /// <summary>Folyamatban (1, 2, 3, 0): új küldés nem indul (BR-51).</summary>
    Folyamatban,

    /// <summary>Sikeres (6, 50): a lánc szempontjából egyenértékű (BR-54).</summary>
    Sikeres,

    /// <summary>Hibás, lezárt (60, DWH hibakód, 901, 902, 999).</summary>
    Hibas,

    /// <summary>Egyeztetésre vár (903): se nem sikeres, se nem hibás (BR-57).</summary>
    Egyeztetesre,

    /// <summary>Régi helyi kód (4, 5): csak olvasásra, új kód nem írja.</summary>
    Regi,
}

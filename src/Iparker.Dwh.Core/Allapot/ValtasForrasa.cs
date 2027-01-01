namespace Iparker.Dwh.Core.Allapot;

/// <summary>
/// Az állapotváltás forrása: az átmenet kulcsának része (BR-53), és az eseménybe is bekerül (BR-52, NFR-15).
/// </summary>
public enum ValtasForrasa
{
    /// <summary>A küldési folyamat: előkészítés, feltöltés (6.9, BR-57, BR-60a, BR-60b, BR-61).</summary>
    Kuldes,

    /// <summary>A megszakadt küldés felismerése induláskor vagy a következő futáskor (BR-55).</summary>
    MegszakadtFelismeres,

    /// <summary>DWH-státuszlekérdezés: esti, napi küldés előtti vagy kézi (FR-03, BR-51, FR-10, BR-62).</summary>
    StatuszLekerdezes,

    /// <summary>Automatikus egyeztetés (BR-55, 6.9a: BR-58, BR-59).</summary>
    Egyeztetes,

    /// <summary>Kézi lánc-igazítás (FR-21, BR-59d).</summary>
    LancIgazitas,

    /// <summary>Megszakadt küldés kézi lezárása (FR-15).</summary>
    AdminLezaras,
}

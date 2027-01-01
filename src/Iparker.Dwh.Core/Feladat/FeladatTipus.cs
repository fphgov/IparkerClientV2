namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A <c>KuldesFeladat.Tipus</c> értékei (SPEC 8.2, 5.2). A tagnevek betűre egyeznek a DB-ben tárolt szöveggel: ez a
/// webes admin modullal közös szerződés része (8.3), átnevezni nem szabad.
/// </summary>
public enum FeladatTipus
{
    /// <summary>Ütemezett napi küldés (FR-01).</summary>
    NapiKuldes,

    /// <summary>Státuszlekérdezés (FR-10, FR-03).</summary>
    StatuszLekerdezes,

    /// <summary>Pótló küldés a BR-10 szerinti időszakra (FR-11).</summary>
    PotloKuldes,

    /// <summary>Csomag előállítása feltöltés nélkül (FR-12).</summary>
    DryRun,

    /// <summary>Az utolsó sikeres küldés ismételt feladása (FR-13, BR-40).</summary>
    Ujrakuldes,

    /// <summary>A következő küldés lánckezdő checksummal indul (FR-14, BR-33).</summary>
    LancUjrainditas,

    /// <summary>Megszakadt (901) küldés kézi lezárása elvetettként (FR-15).</summary>
    KuldesLezarasa,

    /// <summary>DB, Deperson és gateway elérhetőségének ellenőrzése (FR-16).</summary>
    Kapcsolatteszt,

    /// <summary>Kijelölt táblák teljes feladása (FR-18, NY-08).</summary>
    TeljesTablaKuldes,

    /// <summary>A lánc igazítása a DWH nyilvántartásához (FR-21, BR-59d).</summary>
    LancIgazitas,
}

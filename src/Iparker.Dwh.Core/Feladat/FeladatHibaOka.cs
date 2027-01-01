namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Miért érvénytelen egy feladat (FR-19, SPEC 0.11). A felület ebből jeleníti meg az inaktív művelet indokát (11.2);
/// a nevek a webes admin modullal közös szerződés részei (rendszerterv, „Integrációs szerződés”).
/// </summary>
public enum FeladatHibaOka
{
    /// <summary>A típus ezzel a forrással nem indítható (a <c>NapiKuldes</c> csak ütemezett, a kézi típusok csak kézi).</summary>
    NemMegengedettForras,

    /// <summary>A típushoz adatkör kell.</summary>
    AdatkorHianyzik,

    /// <summary>A típushoz nem adható meg adatkör (<c>Kapcsolatteszt</c>).</summary>
    AdatkorNemAdhatoMeg,

    /// <summary>Nincs ilyen azonosítójú küldött adatkör.</summary>
    IsmeretlenAdatkor,

    /// <summary>A típushoz indoklás kell (8.2: FR-13, 14, 15, 18, 21); csak szóköz nem indoklás.</summary>
    IndoklasHianyzik,

    /// <summary>Az indoklás hosszabb az oszlopnál (1000 karakter, 8.2).</summary>
    IndoklasTulHosszu,

    /// <summary>A típus nem értelmez egy megadott paramétert (pl. pótló küldésnél időszak, FR-11).</summary>
    NemErtelmezettParameter,

    /// <summary>Az időszaknak csak az egyik vége van megadva, vagy lánc-igazításnál hiányzik.</summary>
    IdoszakHianyos,

    /// <summary>Az időszak eleje későbbi, mint a vége (R-18).</summary>
    IdoszakForditott,

    /// <summary>Az időszak vége későbbi, mint a tegnapi nap (BR-15).</summary>
    IdoszakJovobeli,

    /// <summary>Lánc-igazításnál hiányzik a DWH szerinti időszak forrása (FR-21).</summary>
    DwhForrasHianyzik,

    /// <summary>Az adatkörnek futó vagy függő (1, 2, 3, 0) küldése van (BR-51, FR-19).</summary>
    FolyamatbanLevoKuldes,

    /// <summary>Az adatkör utolsó sikeres küldése után bizonytalan (903) küldés egyeztetésre vár (BR-57).</summary>
    BizonytalanKuldes,

    /// <summary>Az adatkör utolsó sikeres küldése után feltöltés közben megszakadt küldés admin döntésre vár (BR-55).</summary>
    MegszakadtFeltoltes,

    /// <summary>Az adatkörben még nincs sikeres küldés (BR-13).</summary>
    NincsSikeresKuldes,

    /// <summary>A lánc naprakész, nincs küldendő időszak (BR-10, R-18).</summary>
    LancNaprakesz,

    /// <summary>A típushoz küldés megadása kell.</summary>
    KuldesHianyzik,

    /// <summary>A megadott küldés nem létezik, vagy más adatkörhöz tartozik.</summary>
    KuldesNemTalalhato,

    /// <summary>A megadott küldés nem függő (3, 0): a státusza nem kérdezhető (FR-10).</summary>
    KuldesNemFuggo,

    /// <summary>A megadott küldésnek nincs DWH <c>documentId</c>-ja.</summary>
    NincsDokumentumAzonosito,

    /// <summary>Nincs függő (3, 0) küldés, amelynek a státusza lekérdezhető (FR-10).</summary>
    NincsFuggoKuldes,

    /// <summary>Újraküldeni csak az adatkör utolsó sikeres küldését lehet (FR-13, BR-40).</summary>
    NemUtolsoSikeres,

    /// <summary>A küldés nem zárható le kézzel: csak a megszakadt (901) küldés (FR-15, 6.9).</summary>
    KuldesNemZarhatoLe,

    /// <summary>A típus jelenleg nem indítható (<c>TeljesTablaKuldes</c>, amíg az NY-08 nyitott).</summary>
    NemTamogatott,

    /// <summary>
    /// A <c>Parameterek</c> JSON nem olvasható: formai hiba, ismeretlen mező vagy rossz típusú érték (8.2, rendszerterv
    /// „Integrációs szerződés”). Csak a worker adja: a felület a saját bemenetéből írja a JSON-t.
    /// </summary>
    HibasParameterek,
}

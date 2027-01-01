using static Iparker.Dwh.Core.Adatkorok.DeperszonEljarasok;
using static Iparker.Dwh.Core.Adatkorok.DwhTipus;
using static Iparker.Dwh.Core.Adatkorok.OszlopLeiro;

namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// Az üzlet adatkör (AdatkorId = 6) állományai (6.1). Oszlopok: üzleti melléklet v3.1;
/// forrásmezők: a régi kliens <c>UzletPackage.cs</c>; fieldMapping: BR-04.
/// </summary>
internal static class UzletLeirok
{
    public const int AdatkorId = 6;

    // A régi kliens SafeGetInt hívása NULL-ra (és hiányzó oszlopra) 0-t ír (kompatibilitás).
    private const string Nulla = "0";

    public static AdatkorLeiro Letrehoz() => new(
        "uzlet",
        AdatkorId,
        [
            Bevasarlokp(),
            Uzlet(),
            UzletTermek(),
            Uzem(),
            Tulajdonos(),
            Esemeny(),
            Nyitvatartas(),
            Szutrend(),
            Szakhathoz(),
            Kulonengedely(),
            UzletKertevJell(),
            UzletTermekKertevJell(),
            UzletKertevForm(),
            UzletTermekKertevForm(),
        ]);

    private static AllomanyLeiro Bevasarlokp() => new(
        "bevasarlokp",
        new ForrasLeiro("Bevasarlokp"),
        [
            Db("bevkp_nev", Karakteres, "bevkp_nev", deperszon: Egyeb),
            Db("bevkp_azon", Azonosito, "bevkp_azon", pk: true),
            Ures("cim_azon", Azonosito),
            Db("irsz", Azonosito, "irsz"),
            Db("telepules", Karakteres, "telepules"),

            // A régi kliens itt „v” eljárásnevet küldött; javítva (R-22).
            Db("kozter_nev", Karakteres, "kozter_nev", deperszon: Egyeb),
            Db("kozter_jell", Karakteres, "kozter_jell", deperszon: Egyeb),
            Db("hazszam", Karakteres, "hazszam", deperszon: Egyeb),
            Db("cim_kieg", Karakteres, "cim_kieg", deperszon: Egyeb),

            // A Bevasarlokp táblában nincs hrsz; a régi kliens itt kivételt dobott (R-24). A fieldMappingben marad (BR-04).
            Ures("hrsz", Karakteres, deperszon: Egyeb),
        ]);

    private static AllomanyLeiro Uzlet() => new(
        "uzlet",
        new ForrasLeiro("Uzlet"),
        [
            Db("uzlet_nev", Karakteres, "uzlet_nev", deperszon: Egyeb),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true, nullErtek: Nulla),
            Db("bevkp_azon", Azonosito, "bevkp_azon", nullErtek: Nulla),

            // Az Uzlet táblában nincs cim_azon; a régi kliens SafeGetInt-je ezért mindig 0-t ír.
            Allando("cim_azon", Azonosito, Nulla),
            Db("irsz", Azonosito, "irsz"),
            Db("telepules", Karakteres, "telepules"),
            Db("kozter_nev", Karakteres, "kozter_nev", deperszon: Egyeb),
            Db("kozter_jell", Karakteres, "kozter_jell", deperszon: Egyeb),
            Db("hazszam", Karakteres, "hazszam", deperszon: Egyeb),
            Db("cim_kieg", Karakteres, "cim_kieg", deperszon: Egyeb),
            Db("hrsz", Karakteres, "hrsz", deperszon: Egyeb),
            Db("statusz", Azonosito, "statusz"),
            Db("tipus_azon", Azonosito, "tipus_azon"),
            Db("jogcim", Azonosito, "jogcim"),
            Db("nyilv_szam", Azonosito, "nyilv_szam"),
            Db("nyilv_dat", Datum, "nyilv_dat"),
            Db("uzem_azon", Azonosito, "uzem_azon"),
            Db("nyitva_azon", Azonosito, "nyitva_azon", nullErtek: Nulla),
            Db("berletdat", Datum, "berletdat"),
            Db("alapterulet", Numerikus, "alapterulet"),
            Db("befogkep", Numerikus, "befogkep"),
            Db("vk_azon", Karakteres, "vk_azon"),
            Db("vk_dat", Datum, "vk_dat"),
            Db("szeszes", Logikai, "szeszes"),
            Db("zeneszolg_jel", Logikai, "zeneszolg_jel"),
            Db("kertevform_azon", Azonosito, "kertevform_azon"),
            Db("kertevjell_azon", Azonosito, "kertevjell_azon"),
            Db("szezonalis", Logikai, "szezonalis"),
            Db("szezon_kezd_dat", Datum, "szezon_kezd_dat"),
            Db("szezon_zaro_dat", Datum, "szezon_zaro_dat"),
            Db("onk_tul_helys", Logikai, "onk_tul_helys"),
            Db("berszerhido", Logikai, "berszerhido"),
            Db("bejelentes_eloterj_dat", Datum, "bejelentes_eloterj_dat"),
            Db("tevkezd_dat", Datum, "tevkezd_dat"),
            Db("szorakoztatoszolg_jel", Logikai, "szorakoztatoszolg_jel"),
            Db("musorszolg_jel", Logikai, "musorszolg_jel"),
            Db("lathato", Logikai, "lathato"),
            Db("terasz_terulet", Numerikus, "terasz_terulet"),
            Db("terasz_befogkep", Numerikus, "terasz_befogkep"),
            Db("nemuzlet_tipus_azon", Azonosito, "nemuzlet_tipus_azon", nullErtek: Nulla),
            Db("aruter_alapter", Numerikus, "aruter_alapter"),
            Db("parkolo_db", Numerikus, "parkolo_db"),
            Db("parkolo_tav", Numerikus, "parkolo_tav"),
            Db("sajattelek", Logikai, "sajattelek"),
            Db("mastelek", Logikai, "mastelek"),
            Db("kozterterulet", Logikai, "kozterterulet"),
            Db("kozforgmaganut", Logikai, "kozforgmaganut"),
            Db("bej_htlan_ideju", Logikai, "BejHtlanIdeju"),
            Db("bej_lejarat_dat", Datum, "BejLejaratDate"),

            // A régi kliens nem küldi (54 oszlop); a v3.1 szerint az utolsó oszlop (R-23).
            Db("ntak_azon", Azonosito, "ntak_azon"),
        ]);

    private static AllomanyLeiro UzletTermek() => new(
        "uzlettermek",
        new ForrasLeiro("UzletTermek"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Db("termek_azon", Azonosito, "termek_azon", pk: true),
            Db("termekkor_azon", Azonosito, "termekkor_azon", pk: true),
            Db("fotev", Logikai, "fotev"),
        ]);

    // Az üzletekhez tartozó üzemeltetők; a régi kliens: SELECT DISTINCT Uzem.* ... INNER JOIN Uzlet.
    private static AllomanyLeiro Uzem() => new(
        "uzem",
        new ForrasLeiro("Uzem", [new LetezikKapcsoltFeltetel("Uzlet", "uzem_azon", "uzem_azon")]),
        [
            Db("uzem_azon", Azonosito, "uzem_azon", pk: true),
            Db("uzem_nev", Karakteres, "uzem_nev", deperszon: Egyeb),

            // A régi kliens az adószám első 8, illetve első 2 karakterét küldi.
            Eleje("adoszam", Azonosito, "adoszam", 8, deperszon: AdoazonositoCdv),
            Eleje("adoszam_eleje", Azonosito, "adoszam", 2),
            Allando("cim_azon", Azonosito, Nulla),
            Db("irsz", Azonosito, "irsz"),
            Db("telepules", Karakteres, "telepules"),
            Db("kozter_nev", Karakteres, "kozter_nev", deperszon: Egyeb),
            Db("kozter_jell", Karakteres, "kozter_jell", deperszon: Egyeb),
            Db("hazszam", Karakteres, "hazszam", deperszon: Egyeb),
            Db("cim_kieg", Karakteres, "cim_kieg", deperszon: Egyeb),

            // Deperszonalizálás nélkül, mint a régi kliensben (BR-04a, R-13, NY-07).
            Db("egyeb_uzem_azon", Karakteres, "egyeb_uzem_azon"),
        ]);

    private static AllomanyLeiro Tulajdonos() => new(
        "tulajdonos",
        new ForrasLeiro("Tulajdonos"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("tulaj_azon", Azonosito, "tulaj_azon", pk: true),
            Db("tulaj_nev", Karakteres, "tulaj_nev", deperszon: Egyeb),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Ures("cim_azon", Azonosito),
            Db("irsz", Azonosito, "irsz"),
            Db("telepules", Karakteres, "telepules"),
            Db("kozter_nev", Karakteres, "kozter_nev", deperszon: Egyeb),
            Db("kozter_jell", Karakteres, "kozter_jell", deperszon: Egyeb),
            Db("hazszam", Karakteres, "hazszam", deperszon: Egyeb),
            Db("cim_kieg", Karakteres, "cim_kieg", deperszon: Egyeb),
        ]);

    private static AllomanyLeiro Esemeny() => new(
        "esemeny",
        new ForrasLeiro("UzletEsemeny"),
        [
            Db("nyilvesem_azon", Azonosito, "nyilvesem_azon", pk: true),
            Db("uzlet_azon", Azonosito, "uzlet_azon"),
            Db("tipus_azon", Azonosito, "tipus_azon"),
            Db("iktszam", Azonosito, "iktszam"),
            Db("nyilvesem_dat", Datum, "nyilvesem_dat"),
        ]);

    private static AllomanyLeiro Nyitvatartas() => new(
        "nyitvatartas",
        new ForrasLeiro("Nyitvatartas"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("nyitva_azon", Azonosito, "nyitva_azon", pk: true),
            Db("nap_azon", Azonosito, "nap_azon", pk: true),
            Db("nyitv_kezd_ido", Ido, "nyitv_kezd_ido"),
            Db("nyitv_veg_ido", Ido, "nyitv_veg_ido"),
        ]);

    private static AllomanyLeiro Szutrend() => new(
        "szutrend",
        new ForrasLeiro("Szutrend"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("szur_azon", Azonosito, "szur_azon", pk: true),
            Db("uzlet_azon", Azonosito, "uzlet_azon"),
            Db("indulasihely", Karakteres, "indulasihely"),
            Db("celhely", Karakteres, "celhely"),
            Db("helyszin", Karakteres, "helyszin"),
            Db("idopont", Karakteres, "idopont"),
        ]);

    private static AllomanyLeiro Szakhathoz() => new(
        "szakhathoz",
        new ForrasLeiro("Szakhathoz"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("hozzajar_azon", Azonosito, "hozzajar_azon", pk: true),
            Db("szakhat_nev", Karakteres, "szakhat_nev"),
            Db("uzlet_azon", Azonosito, "uzlet_azon"),
            Db("eng_szam", Azonosito, "eng_szam"),
            Db("eng_dat", Datum, "eng_dat"),
        ]);

    private static AllomanyLeiro Kulonengedely() => new(
        "kulonengedely",
        new ForrasLeiro("Kulonengedely"),
        [
            // A Kulonengedely táblában nincs aktiv; a régi kliens itt kivételt dobott (R-24). Törlést nem jelez: mindig 1.
            Allando("aktiv", Logikai, "1"),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Db("termek_azon", Azonosito, "termek_azon", pk: true),
            Db("termekkor_azon", Azonosito, "termekkor_azon", pk: true),
            Db("hatosag_nev", Karakteres, "hatosag_nev"),
            Db("eng_szam", Azonosito, "eng_szam"),
            Db("eng_dat", Datum, "eng_dat"),
        ]);

    // A régi kliens csak a VlatoTipusId > 0 sorokat küldi.
    private static AllomanyLeiro UzletKertevJell() => new(
        "uzletkertevjell",
        new ForrasLeiro("UzletKertevJell", [new PozitivFeltetel("VlatoTipusId")]),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Db("kertevjell_azon", Azonosito, "kertevjell_azon", pk: true),
            Db("vlatotipus_azon", Azonosito, "VlatoTipusId"),
        ]);

    private static AllomanyLeiro UzletTermekKertevJell() => new(
        "uzltermkertevjell",
        new ForrasLeiro("UzletTermekKertevjell"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Db("termek_azon", Azonosito, "termek_azon", pk: true),
            Db("termekkor_azon", Azonosito, "termekkor_azon", pk: true),
            Db("kertevjell_azon", Azonosito, "kertevjell_azon", pk: true),
        ]);

    private static AllomanyLeiro UzletKertevForm() => new(
        "uzletkertevform",
        new ForrasLeiro("UzletKertevForm"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Db("kertevform_azon", Azonosito, "kertevform_azon", pk: true),
        ]);

    private static AllomanyLeiro UzletTermekKertevForm() => new(
        "uzltermkertevform",
        new ForrasLeiro("UzletTermekKertevform"),
        [
            Db("aktiv", Logikai, "aktiv"),
            Db("uzlet_azon", Azonosito, "uzlet_azon", pk: true),
            Db("termek_azon", Azonosito, "termek_azon", pk: true),
            Db("termekkor_azon", Azonosito, "termekkor_azon", pk: true),
            Db("kertevform_azon", Azonosito, "kertevform_azon", pk: true),
        ]);
}

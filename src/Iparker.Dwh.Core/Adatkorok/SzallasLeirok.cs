using static Iparker.Dwh.Core.Adatkorok.DeperszonEljarasok;
using static Iparker.Dwh.Core.Adatkorok.DwhTipus;
using static Iparker.Dwh.Core.Adatkorok.OszlopLeiro;

namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// A szálláshely adatkör (AdatkorId = 3) állományai (6.1). Oszlopok: üzleti melléklet v3.1;
/// forrásmezők: a régi kliens <c>Package.cs</c>; fieldMapping: BR-04.
/// </summary>
internal static class SzallasLeirok
{
    public const int AdatkorId = 3;

    public static AdatkorLeiro Letrehoz() => new(
        "szallas",
        AdatkorId,
        [Esemeny(), Forg(), Szhely(), Uzem(), NtakEllenorzes()]);

    private static AllomanyLeiro Szhely() => new(
        "szhely",
        new ForrasLeiro("Szhely"),
        [
            Db("szhely_nev", Karakteres, "Szhelynev", deperszon: Egyeb),
            Db("szhely_azon", Azonosito, "SzhelyAzon", pk: true),
            Ures("cim_azon", Azonosito),
            Db("irsz", Azonosito, "Irsz"),
            Db("telepules", Karakteres, "Telepules"),
            Db("kozter_nev", Karakteres, "KozterNev", deperszon: Egyeb),
            Db("kozter_jell", Karakteres, "KozterJell", deperszon: Egyeb),
            Db("cim_hazsz", Karakteres, "CimHazsz", deperszon: Egyeb),
            Db("cim_kieg", Karakteres, "CimKieg", deperszon: Egyeb),
            Db("hrsz", Karakteres, "Hrsz", deperszon: Egyeb),
            Db("statusz", Azonosito, "StatuszId"),
            Db("uzleti_cel", Logikai, "UzletiCel"),
            Db("tipus", Azonosito, "TipusId"),
            Db("kategoria", Azonosito, "KategoriaId"),
            Db("uzem_azon", Azonosito, "UzemAzon"),
            Db("jogcim", Azonosito, "JogcimId"),
            Db("nyitva_jelleg", Azonosito, "NyitvaJellegId"),
            Db("nyilv_szam", Azonosito, "NyilvAzon"),
            Db("nyilv_dat", Datum, "NyilvDat"),
            Db("szobaszam", Numerikus, "Szobaszam"),
            Db("teruletegyseg", Numerikus, "Teruletegyseg"),
            Db("agyszam", Numerikus, "Agyszam"),
            Db("teruletkorl", Karakteres, "TeruletKorl"),
            Db("idokorl", Karakteres, "IdoKorl"),
            Db("ideigidot", Karakteres, "IdeigIdot"),
            Db("berletdat", Datum, "BerletDat"),
            Db("elelmiszer", Logikai, "Elelmiszer"),
            Db("honvedsegi", Logikai, "Honvedsegi"),
            Db("hszemlekell", Logikai, "HSzemleKell"),
            Db("gyogymegnev", Logikai, "GyogyMegnev"),
            Db("allfelugyuzemelt", Logikai, "AllFelugyuzemelt"),
            Db("fotevvegzettszolg", Logikai, "FotevVegzettSzolg"),
            Db("szoftver_azon", Azonosito, "SzoftverAzon"),
            Db("szoftver_bejelentes_dat", Datum, "SzoftverBejelentesDate"),
            Db("ntak_reg_dat", Datum, "NTAKRegDate"),
            Db("ntak_adatszolg_dat", Datum, "NTAKAdatszolgDate"),
            Db("dok_csatolva", Logikai, "DokCsatolva"),

            // A régi kliens üresen küldte, pedig a DB-ben van (R-23).
            Db("ntak_azon", Azonosito, "ntak_azon"),
        ]);

    // A szálláshelyekhez tartozó üzemeltetők; a régi kliens: SELECT DISTINCT Uzem.* ... INNER JOIN Szhely.
    private static AllomanyLeiro Uzem() => new(
        "uzem",
        new ForrasLeiro("Uzem", [new LetezikKapcsoltFeltetel("Szhely", "UzemAzon", "uzem_azon")]),
        [
            Db("uzem_azon", Azonosito, "uzem_azon", pk: true),
            Db("uzem_nev", Karakteres, "uzem_nev", deperszon: Egyeb),

            // A régi kliens az adószám első 8, illetve első 2 karakterét küldi.
            Eleje("adoazonosito", Azonosito, "adoszam", 8, deperszon: AdoazonositoCdv),
            Eleje("adoazonosito_eleje", Azonosito, "adoszam", 2),
            Db("hataron_atnyulo", Logikai, "hataron_atnyulo"),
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
        new ForrasLeiro("Esemeny"),
        [
            Db("szhely_azon", Azonosito, "SzhelyId", pk: true),
            Db("esemeny", Azonosito, "EsemenyId", pk: true),
            Db("iktszam", Azonosito, "IktSzam", pk: true),
            Db("nyilvdat", Datum, "NyilvDat", pk: true),
        ]);

    private static AllomanyLeiro Forg() => new(
        "forg",
        new ForrasLeiro("Forg"),
        [
            Db("szhely_azon", Azonosito, "SzhelyId", pk: true),
            Db("ev", Ev, "Ev", pk: true),
            Db("kul_vendeg", Numerikus, "KulVendeg"),
            Db("kul_vendegej", Numerikus, "KulVendegej"),
            Db("bel_vendeg", Numerikus, "BelVendeg"),
            Db("bel_vendegej", Numerikus, "BelVendegej"),
        ]);

    private static AllomanyLeiro NtakEllenorzes() => new(
        "ntakellenorzes",
        new ForrasLeiro("NTAKEllenorzes"),
        [
            Db("ntak_ell_azon", Azonosito, "NTAKEllAzon", pk: true),
            Db("szhely_azon", Azonosito, "SzhelyAzon"),
            Db("eloiras_ev", Ev, "EloirasEv"),
            Db("ellenorzes_dat", Datum, "EllenorzesDate"),
            Db("megtortent", Logikai, "Megtortent"),
        ]);
}

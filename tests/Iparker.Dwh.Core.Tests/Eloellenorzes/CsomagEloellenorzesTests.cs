using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Eloellenorzes;

namespace Iparker.Dwh.Core.Tests.Eloellenorzes;

/// <summary>Feladó oldali előellenőrzés (FR-07), hibakódonként a DWH katalógusa (v4.1) szerint.</summary>
public sealed class CsomagEloellenorzesTests
{
    private const string Szhely = "szhely";

    public static TheoryData<string> AdatkorKodok => ["szallas", "uzlet"];

    [Theory]
    [MemberData(nameof(AdatkorKodok))]
    public void FR07_a_formazokkal_keszult_csomag_minden_allomanya_rendben(string kod)
    {
        var eredmeny = TesztCsomag.Ervenyes(Adatkor(kod), sorDb: 5).Ellenoriz();

        Assert.True(eredmeny.Rendben, string.Join("; ", eredmeny.Hibak.Select(h => h.Uzenet())));
    }

    [Theory]
    [MemberData(nameof(AdatkorKodok))]
    public void FR07_ures_allomany_nem_ures_csomagban_rendben_BR23(string kod)
    {
        var adatkor = Adatkor(kod);
        var csomag = TesztCsomag.Ervenyes(adatkor, 2, adatkor.Allomanyok[0].Nev);

        Assert.True(csomag.Ellenoriz().Rendben);
        Assert.Single(csomag.Sorok(csomag.Dat(adatkor.Allomanyok[0].Nev)));
    }

    [Theory]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222_1.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222_12.tar.gz")]
    public void FR07_csomagverzioval_a_csomagnev_rendben_BR05(string nev)
    {
        var csomag = Szallas();
        csomag.Nev = nev;

        Assert.True(csomag.Ellenoriz().Rendben);
    }

    // 54 – karakterkódolás (BR-09b)
    [Fact]
    public void FR07_54_BOM_eseten_hiba()
    {
        var csomag = Szallas();
        csomag.Allomanyok[csomag.Dat(Szhely)] = (byte[])[0xEF, 0xBB, 0xBF, .. csomag.Allomanyok[csomag.Dat(Szhely)].ToArray()];

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Karakterkodolas);
        Assert.Equal(csomag.Dat(Szhely), hiba.Allomany);
    }

    [Fact]
    public void FR07_54_nem_UTF8_bajt_eseten_hiba()
    {
        var csomag = Szallas();

        // ISO-8859-2 „ő” (0xF5) egy UTF-8 szövegben.
        csomag.Allomanyok[csomag.Dat(Szhely)] = (byte[])[.. csomag.Allomanyok[csomag.Dat(Szhely)].ToArray(), 0xF5];

        Assert.Equal([DwhHibakod.Karakterkodolas], Kodok(csomag.Ellenoriz()));
    }

    [Fact]
    public void FR07_54_a_naplo_kodolasa_is()
    {
        var csomag = Szallas();
        csomag.Allomanyok[csomag.NaploNev] = (byte[])[0xEF, 0xBB, 0xBF, .. csomag.Allomanyok[csomag.NaploNev].ToArray()];

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Karakterkodolas);
        Assert.Equal(csomag.NaploNev, hiba.Allomany);
    }

    // 28 – sorvégjel (BR-07)
    [Fact]
    public void FR07_28_CRLF_sorveg_eseten_hiba_soronkent()
    {
        var csomag = Szallas();
        csomag.Szoveg(csomag.Dat(Szhely), csomag.Szoveg(csomag.Dat(Szhely)).Replace("\n", "\r\n", StringComparison.Ordinal));

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Sorvegjel);
        Assert.Equal(3, hiba.HibasSorokSzama);
        Assert.Equal([1, 2, 3], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_28_zaro_sorveg_eseten_hiba()
    {
        var csomag = Szallas();
        csomag.Szoveg(csomag.Dat(Szhely), csomag.Szoveg(csomag.Dat(Szhely)) + "\n");

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Sorvegjel);
        Assert.Equal([5], hiba.ElsoSorok);
    }

    // 20 – oszlopszerkezet
    [Fact]
    public void FR07_20_eltero_fejlec_eseten_hiba()
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.Dat(Szhely));
        sorok[0] = sorok[0].Replace("szhely_nev", "szhelynev", StringComparison.Ordinal);
        csomag.Sorok(csomag.Dat(Szhely), sorok);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Oszlopszerkezet);
        Assert.Equal([1], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_20_tisztitatlan_elvalaszto_a_mezoben_hiba_BR07a()
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 2, "szhely_nev", "Panzió | Kft.");

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Oszlopszerkezet);
        Assert.Equal([3], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_20_ures_sor_es_hianyzo_mezo_eseten_hiba()
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.Dat(Szhely));
        sorok[1] = string.Empty;
        sorok[3] = sorok[3][..sorok[3].LastIndexOf('|')];
        csomag.Sorok(csomag.Dat(Szhely), sorok);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Oszlopszerkezet);
        Assert.Equal(2, hiba.HibasSorokSzama);
        Assert.Equal([2, 4], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_20_ures_tartalom_eseten_hiba()
    {
        var csomag = Szallas();
        csomag.Szoveg(csomag.Dat(Szhely), string.Empty);

        Assert.Equal([DwhHibakod.Oszlopszerkezet], Kodok(csomag.Ellenoriz()));
    }

    // 29 – egyediség
    [Fact]
    public void FR07_29_ismetlodo_kulcs_eseten_hiba()
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.Dat(Szhely));
        sorok[3] = sorok[1];
        csomag.Sorok(csomag.Dat(Szhely), sorok);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Egyediseg);
        Assert.Equal([4], hiba.ElsoSorok);
        Assert.Equal(string.Join(',', AdatkorLeirok.Szallas.Allomany(Szhely).ElsodlegesKulcs), hiba.Oszlop);
    }

    [Fact]
    public void FR07_29_csak_a_kulcs_szamit_a_tobbi_mezo_ismetlodhet()
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 1, "telepules", "Budapest");
        csomag.Mezo(Szhely, 2, "telepules", "Budapest");

        Assert.True(csomag.Ellenoriz().Rendben);
    }

    // 58 – üres kulcsmező
    [Fact]
    public void FR07_58_ures_kulcsmezo_eseten_hiba()
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 1, "szhely_azon", string.Empty);
        csomag.Mezo(Szhely, 3, "szhely_azon", string.Empty);

        // Az üres kulcsú sorok egyediségét nem vizsgálja (a 58 már jelzi).
        var hiba = Assert.Single(csomag.Ellenoriz().Hibak);
        Assert.Equal(DwhHibakod.UresKulcsmezo, hiba.Hibakod);
        Assert.Equal("szhely_azon", hiba.Oszlop);
        Assert.Equal([2, 4], hiba.ElsoSorok);
    }

    // 59 – az első öt oszlop azonosítói és a PIR a névben
    [Theory]
    [InlineData("ak_azon", "uzlet")]
    [InlineData("csomag_pir_azon", "735639")]
    [InlineData("szr_azon", "IPARKER")]
    public void FR07_59_azonosito_mezo_elterese_eseten_hiba(string oszlop, string ertek)
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 2, oszlop, ertek);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Azonositok);
        Assert.Equal(oszlop, hiba.Oszlop);
        Assert.Equal([3], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_59_rossz_PIR_az_allomany_neveben()
    {
        var csomag = Szallas();
        var jo = csomag.Dat(Szhely);
        var rossz = jo.Replace("_735638_szhely_", "_735639_szhely_", StringComparison.Ordinal);
        csomag.Allomanyok[rossz] = csomag.Allomanyok[jo];
        csomag.Allomanyok.Remove(jo);

        var eredmeny = csomag.Ellenoriz();
        Assert.Equal(rossz, Egyetlen(eredmeny, DwhHibakod.Azonositok).Allomany);

        // A naplóban a jó név szerepel, az a csomagban nincs.
        Assert.Equal(jo, Egyetlen(eredmeny, DwhHibakod.HianyzoAllomany).Allomany);
    }

    // 53 – időszak
    [Theory]
    [InlineData("idoszak_tol", "2026-12-11")]
    [InlineData("idoszak_ig", "2026-12-23")]
    public void FR07_53_idoszak_mezo_elterese_eseten_hiba(string oszlop, string ertek)
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 1, oszlop, ertek);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Idoszak);
        Assert.Equal(oszlop, hiba.Oszlop);
        Assert.Equal([2], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_53_a_naplo_idoszaka_is()
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.NaploNev);
        sorok[1] = sorok[1].Replace("|2026-12-22|", "|2026-12-21|", StringComparison.Ordinal);
        csomag.Sorok(csomag.NaploNev, sorok);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Idoszak);
        Assert.Equal(csomag.NaploNev, hiba.Allomany);
        Assert.Equal("idoszak_ig", hiba.Oszlop);
        Assert.Equal([2], hiba.ElsoSorok);
    }

    // 51 – név
    [Theory]
    [InlineData("test_iparker_szallas_735638_735638_20261212_20261222.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222_0.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222_01.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222_x.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222_.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261221.tar.gz")]
    [InlineData("iparker_uzlet_735638_735638_20261212_20261222.tar.gz")]
    [InlineData("iparker_szallas_735638_735638_20261212_20261222.tgz")]
    public void FR07_51_rossz_csomagnev_eseten_hiba(string nev)
    {
        var csomag = Szallas();
        csomag.Nev = nev;

        Assert.Equal(nev, Egyetlen(csomag.Ellenoriz(), DwhHibakod.Nev).Allomany);
    }

    [Fact]
    public void FR07_51_rossz_allomanynev_eseten_hiba()
    {
        var csomag = Szallas();
        var jo = csomag.Dat(Szhely);
        var rossz = jo.Replace("_20261222.dat", "_20261221.dat", StringComparison.Ordinal);
        csomag.Allomanyok[rossz] = csomag.Allomanyok[jo];
        csomag.Allomanyok.Remove(jo);

        var eredmeny = csomag.Ellenoriz();
        Assert.Equal(rossz, Egyetlen(eredmeny, DwhHibakod.Nev).Allomany);
        Assert.Equal(jo, Egyetlen(eredmeny, DwhHibakod.HianyzoAllomany).Allomany);
    }

    // 18 – a napló sorszáma (BR-09)
    [Fact]
    public void FR07_18_a_naplo_sor_db_elterese_eseten_hiba()
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.NaploNev);
        var index = Array.FindIndex(sorok, s => s.StartsWith(csomag.Dat(Szhely)[..^4] + "|", StringComparison.Ordinal));
        sorok[index] = sorok[index][..sorok[index].LastIndexOf('|')] + "|4";
        csomag.Sorok(csomag.NaploNev, sorok);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.NaploSorszam);
        Assert.Equal(csomag.Dat(Szhely), hiba.Allomany);
    }

    [Fact]
    public void FR07_18_egy_sor_torlese_eseten_hiba()
    {
        var csomag = Szallas();
        csomag.Sorok(csomag.Dat(Szhely), csomag.Sorok(csomag.Dat(Szhely))[..^1]);

        Assert.Equal([DwhHibakod.NaploSorszam], Kodok(csomag.Ellenoriz()));
    }

    // 16, 17, 19 – a napló és az állománykészlet
    [Fact]
    public void FR07_16_naplo_nelkul_hiba()
    {
        var csomag = Szallas();
        csomag.Allomanyok.Remove(csomag.NaploNev);

        var hiba = Assert.Single(csomag.Ellenoriz().Hibak);
        Assert.Equal(DwhHibakod.NincsNaplo, hiba.Hibakod);
        Assert.Equal(csomag.NaploNev, hiba.Allomany);
    }

    [Fact]
    public void FR07_19_a_naploban_szereplo_allomany_hianyzik()
    {
        var csomag = Szallas();
        csomag.Allomanyok.Remove(csomag.Dat(Szhely));

        var eredmeny = csomag.Ellenoriz();
        Assert.Equal(csomag.Dat(Szhely), Egyetlen(eredmeny, DwhHibakod.HianyzoAllomany).Allomany);
        Assert.Equal(csomag.NaploNev, Egyetlen(eredmeny, DwhHibakod.AllomanySzam).Allomany);
    }

    [Fact]
    public void FR07_17_hianyzo_allomany_a_naplobol_is_hianyzik()
    {
        var csomag = Szallas();
        var alapnev = csomag.Dat(Szhely)[..^4];
        csomag.Allomanyok.Remove(csomag.Dat(Szhely));
        csomag.Sorok(csomag.NaploNev, [.. csomag.Sorok(csomag.NaploNev).Where(s => !s.StartsWith(alapnev + "|", StringComparison.Ordinal))]);

        var hiba = Assert.Single(csomag.Ellenoriz().Hibak);
        Assert.Equal(DwhHibakod.AllomanySzam, hiba.Hibakod);
        Assert.Equal(csomag.Dat(Szhely), hiba.Allomany);
    }

    [Fact]
    public void FR07_17_tobblet_allomany_eseten_hiba()
    {
        var csomag = Szallas();
        csomag.Allomanyok["iparker_szallas_735638_szhely2_735638_20261212_20261222.dat"] = csomag.Allomanyok[csomag.Dat(Szhely)];

        var eredmeny = csomag.Ellenoriz();
        Assert.Equal([DwhHibakod.Nev, DwhHibakod.AllomanySzam], Kodok(eredmeny));
    }

    // 41 – a napló formátuma
    [Theory]
    [InlineData("iparker_szallas_735638_szhely_735638_20261212_20261222|2026-12-12|2026-12-22")]
    [InlineData("iparker_szallas_735638_szhely_735638_20261212_20261222|2026-12-12|2026-12-22|3|x")]
    [InlineData("iparker_szallas_735638_szhely_735638_20261212_20261222|2026.12.12|2026-12-22|3")]
    [InlineData("iparker_szallas_735638_szhely_735638_20261212_20261222|2026-12-12|20261222|3")]
    [InlineData("iparker_szallas_735638_szhely_735638_20261212_20261222|2026-12-12|2026-12-22|-1")]
    [InlineData("iparker_szallas_735638_szhely_735638_20261212_20261222|2026-12-12|2026-12-22|")]
    [InlineData("Iparker.szhely|2026-12-12|2026-12-22|3")]
    [InlineData("")]
    public void FR07_41_rossz_naplosor_eseten_hiba(string sor)
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.NaploNev);
        var index = Array.FindIndex(sorok, s => s.StartsWith(csomag.Dat(Szhely)[..^4] + "|", StringComparison.Ordinal));
        sorok[index] = sor;
        csomag.Sorok(csomag.NaploNev, sorok);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.NaploFormatum);
        Assert.Equal(csomag.NaploNev, hiba.Allomany);
        Assert.Equal([index + 1], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_41_ismetlodo_naplosor_eseten_hiba()
    {
        var csomag = Szallas();
        var sorok = csomag.Sorok(csomag.NaploNev);
        csomag.Sorok(csomag.NaploNev, [.. sorok, sorok[0]]);

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.NaploFormatum);
        Assert.Equal([sorok.Length + 1], hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_41_CRLF_a_naploban()
    {
        var csomag = Szallas();
        csomag.Szoveg(csomag.NaploNev, csomag.Szoveg(csomag.NaploNev).Replace("\n", "\r\n", StringComparison.Ordinal));

        Assert.Equal([DwhHibakod.NaploFormatum], Kodok(csomag.Ellenoriz()));
    }

    // Gyűjtés és üzenet
    [Fact]
    public void FR07_sok_hibas_sor_eseten_a_darabszam_teljes_a_sorszam_legfeljebb_tiz()
    {
        var csomag = TesztCsomag.Ervenyes(AdatkorLeirok.Szallas, sorDb: 15);
        for (var i = 1; i <= 15; i++)
        {
            csomag.Mezo(Szhely, i, "ak_azon", "uzlet");
        }

        var hiba = Egyetlen(csomag.Ellenoriz(), DwhHibakod.Azonositok);
        Assert.Equal(15, hiba.HibasSorokSzama);
        Assert.Equal(Enumerable.Range(2, CsomagEloellenorzes.MaxSorszam), hiba.ElsoSorok);
    }

    [Fact]
    public void FR07_tobb_hiba_egyszerre_mind_megjelenik()
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 1, "szhely_azon", string.Empty);
        csomag.Mezo(Szhely, 2, "idoszak_tol", "2026-01-01");
        csomag.Nev = "rossz.tar.gz";

        Assert.Equal([DwhHibakod.Nev, DwhHibakod.UresKulcsmezo, DwhHibakod.Idoszak], Kodok(csomag.Ellenoriz()));
    }

    [Fact]
    public void FR07_NFR30_az_uzenet_mezoerteket_nem_tartalmaz()
    {
        var csomag = Szallas();
        csomag.Mezo(Szhely, 1, "ak_azon", "TITKOS_ERTEK");
        csomag.Mezo(Szhely, 2, "szhely_nev", "Kovács | János");

        var uzenetek = csomag.Ellenoriz().Hibak.Select(h => h.Uzenet()).ToList();

        Assert.Equal(2, uzenetek.Count);
        Assert.All(uzenetek, u => Assert.DoesNotContain("TITKOS", u, StringComparison.Ordinal));
        Assert.All(uzenetek, u => Assert.DoesNotContain("Kovács", u, StringComparison.Ordinal));
        Assert.Contains("DWH 59", uzenetek[0], StringComparison.Ordinal);
        Assert.Contains("oszlop: ak_azon", uzenetek[0], StringComparison.Ordinal);
        Assert.Contains("1 esetben, sor: 2", uzenetek[0], StringComparison.Ordinal);
    }

    [Fact]
    public void FR07_allomanyszintu_hiba_uzenete_sorszam_nelkul()
    {
        var hiba = new EloellenorzesHiba(DwhHibakod.NincsNaplo, "x.log", null, 1, []);

        Assert.Equal("DWH 16 (a napló nem létezik): x.log", hiba.Uzenet());
    }

    [Fact]
    public void FR07_minden_hibakodnak_van_leirasa()
    {
        int[] kodok =
        [
            DwhHibakod.NincsNaplo, DwhHibakod.AllomanySzam, DwhHibakod.NaploSorszam, DwhHibakod.HianyzoAllomany,
            DwhHibakod.Oszlopszerkezet, DwhHibakod.Sorvegjel, DwhHibakod.Egyediseg, DwhHibakod.NaploFormatum,
            DwhHibakod.Nev, DwhHibakod.Idoszak, DwhHibakod.Karakterkodolas, DwhHibakod.UresKulcsmezo,
            DwhHibakod.Azonositok,
        ];

        Assert.Equal([16, 17, 18, 19, 20, 28, 29, 41, 51, 53, 54, 58, 59], kodok);
        Assert.All(kodok, k => Assert.NotEmpty(DwhHibakod.Leiras(k)));
        Assert.Throws<ArgumentOutOfRangeException>(() => DwhHibakod.Leiras(50));
    }

    [Fact]
    public void FR07_eltero_adatkor_es_null_argumentum_programhiba()
    {
        var csomag = Szallas();

        Assert.Throws<ArgumentException>(() => CsomagEloellenorzes.Ellenoriz(AdatkorLeirok.Uzlet, csomag.Fejresz, csomag.Nev, csomag.Allomanyok));
        Assert.Throws<ArgumentNullException>(() => CsomagEloellenorzes.Ellenoriz(null!, csomag.Fejresz, csomag.Nev, csomag.Allomanyok));
        Assert.Throws<ArgumentNullException>(() => CsomagEloellenorzes.Ellenoriz(csomag.Adatkor, null!, csomag.Nev, csomag.Allomanyok));
        Assert.Throws<ArgumentNullException>(() => CsomagEloellenorzes.Ellenoriz(csomag.Adatkor, csomag.Fejresz, null!, csomag.Allomanyok));
        Assert.Throws<ArgumentNullException>(() => CsomagEloellenorzes.Ellenoriz(csomag.Adatkor, csomag.Fejresz, csomag.Nev, null!));
    }

    private static TesztCsomag Szallas() => TesztCsomag.Ervenyes(AdatkorLeirok.Szallas);

    private static AdatkorLeiro Adatkor(string kod) => AdatkorLeirok.Osszes.Single(a => a.Kod == kod);

    private static int[] Kodok(EloellenorzesEredmeny eredmeny) => [.. eredmeny.Hibak.Select(h => h.Hibakod)];

    private static EloellenorzesHiba Egyetlen(EloellenorzesEredmeny eredmeny, int kod) =>
        Assert.Single(eredmeny.Hibak, h => h.Hibakod == kod);
}

using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Tests.Adatkorok;

/// <summary>Az adatkör-leírók invariánsai (BR-01, BR-04, BR-04a, BR-06a, BR-08a, 6.1).</summary>
public sealed class AdatkorLeiroTests
{
    [Fact]
    public void BR01_a_modell_mind_a_19_allomanyt_leirja()
    {
        Assert.Equal(3, AdatkorLeirok.Szallas.AdatkorId);
        Assert.Equal(6, AdatkorLeirok.Uzlet.AdatkorId);
        Assert.Equal(
            ["esemeny", "forg", "szhely", "uzem", "ntakellenorzes"],
            AdatkorLeirok.Szallas.Allomanyok.Select(a => a.Nev));
        Assert.Equal(
            [
                "bevasarlokp", "uzlet", "uzlettermek", "uzem", "tulajdonos", "esemeny", "nyitvatartas",
                "szutrend", "szakhathoz", "kulonengedely", "uzletkertevjell", "uzltermkertevjell",
                "uzletkertevform", "uzltermkertevform",
            ],
            AdatkorLeirok.Uzlet.Allomanyok.Select(a => a.Nev));
    }

    [Fact]
    public void Minden_allomany_az_elso_ot_kozos_oszloppal_kezdodik()
    {
        foreach (var allomany in AdatkorLeirok.Osszes.SelectMany(a => a.Allomanyok))
        {
            Assert.Equal(
                ["szr_azon", "ak_azon", "csomag_pir_azon", "idoszak_tol", "idoszak_ig"],
                allomany.Oszlopok.Take(5).Select(o => o.Nev));
            Assert.All(allomany.Oszlopok.Take(5), o => Assert.IsType<FejreszForras>(o.Forras));
            Assert.All(allomany.Oszlopok.Skip(5), o => Assert.IsNotType<FejreszForras>(o.Forras));
        }
    }

    [Theory]
    [InlineData("szallas", "uzem", "uzem_nev|egyeb,adoazonosito|adoazonosito_cdv,kozter_nev|egyeb,kozter_jell|egyeb,hazszam|egyeb,cim_kieg|egyeb")]
    [InlineData("szallas", "szhely", "szhely_nev|egyeb,kozter_nev|egyeb,kozter_jell|egyeb,cim_hazsz|egyeb,cim_kieg|egyeb,hrsz|egyeb")]
    [InlineData("uzlet", "bevasarlokp", "bevkp_nev|egyeb,kozter_nev|egyeb,kozter_jell|egyeb,hazszam|egyeb,cim_kieg|egyeb,hrsz|egyeb")]
    [InlineData("uzlet", "uzlet", "uzlet_nev|egyeb,kozter_nev|egyeb,kozter_jell|egyeb,hazszam|egyeb,cim_kieg|egyeb,hrsz|egyeb")]
    [InlineData("uzlet", "tulajdonos", "tulaj_nev|egyeb,kozter_nev|egyeb,kozter_jell|egyeb,hazszam|egyeb,cim_kieg|egyeb")]
    [InlineData("uzlet", "uzem", "uzem_nev|egyeb,adoszam|adoazonosito_cdv,kozter_nev|egyeb,kozter_jell|egyeb,hazszam|egyeb,cim_kieg|egyeb")]
    public void BR04_az_elkuldott_fieldMapping_bajtra_a_SPEC_szerinti(string adatkor, string allomany, string elvart)
    {
        var leiro = AdatkorLeirok.Osszes.Single(a => a.Kod == adatkor).Allomany(allomany);

        Assert.Equal(elvart, leiro.FieldMapping);
        Assert.True(leiro.Deperszonalizalando);
    }

    [Fact]
    public void BR04_csak_a_hat_allomanyt_kell_deperszonalizalni()
    {
        var deperszonalizalando = AdatkorLeirok.Osszes
            .SelectMany(a => a.Allomanyok.Where(x => x.Deperszonalizalando).Select(x => a.Kod + "/" + x.Nev));

        Assert.Equal(
            ["szallas/szhely", "szallas/uzem", "uzlet/bevasarlokp", "uzlet/uzlet", "uzlet/uzem", "uzlet/tulajdonos"],
            deperszonalizalando);
    }

    [Fact]
    public void BR04a_az_egyeb_uzem_azon_nincs_deperszonalizalva()
    {
        var oszlop = AdatkorLeirok.Uzlet.Allomany("uzem").Oszlopok.Single(o => o.Nev == "egyeb_uzem_azon");

        Assert.Null(oszlop.DeperszonEljaras);
    }

    [Fact]
    public void BR08a_a_rendezes_a_delta_oszlop_majd_a_kulcs_forrasoszlopai()
    {
        Assert.Equal(
            ["UtolsoModDatuma", "SzhelyId", "EsemenyId", "IktSzam", "NyilvDat"],
            AdatkorLeirok.Szallas.Allomany("esemeny").RendezesiOszlopok);
        Assert.Equal(
            ["csomag_pir_azon", "szhely_azon", "esemeny", "iktszam", "nyilvdat"],
            AdatkorLeirok.Szallas.Allomany("esemeny").ElsodlegesKulcs);
    }

    [Fact]
    public void Az_uzem_allomanyok_csak_a_kapcsolt_uzemeket_valogatjak()
    {
        Assert.Equal(
            new LetezikKapcsoltFeltetel("Szhely", "UzemAzon", "uzem_azon"),
            Assert.Single(AdatkorLeirok.Szallas.Allomany("uzem").Forras.Feltetelek));
        Assert.Equal(
            new LetezikKapcsoltFeltetel("Uzlet", "uzem_azon", "uzem_azon"),
            Assert.Single(AdatkorLeirok.Uzlet.Allomany("uzem").Forras.Feltetelek));
        Assert.Equal(
            new PozitivFeltetel("VlatoTipusId"),
            Assert.Single(AdatkorLeirok.Uzlet.Allomany("uzletkertevjell").Forras.Feltetelek));
    }

    [Fact]
    public void R23_az_ntak_azon_a_DB_bol_jon()
    {
        Assert.Equal(new DbOszlopForras("ntak_azon"), AdatkorLeirok.Szallas.Allomany("szhely").Oszlopok[^1].Forras);
        Assert.Equal(new DbOszlopForras("ntak_azon"), AdatkorLeirok.Uzlet.Allomany("uzlet").Oszlopok[^1].Forras);
        Assert.Equal("ntak_azon", AdatkorLeirok.Uzlet.Allomany("uzlet").Oszlopok[^1].Nev);
        Assert.Equal(55, AdatkorLeirok.Uzlet.Allomany("uzlet").Oszlopok.Count);
    }

    [Fact]
    public void R24_a_DB_ben_hianyzo_oszlopok_ures_illetve_allando_ertekkel_mennek()
    {
        var hrsz = AdatkorLeirok.Uzlet.Allomany("bevasarlokp").Oszlopok.Single(o => o.Nev == "hrsz");
        var aktiv = AdatkorLeirok.Uzlet.Allomany("kulonengedely").Oszlopok.Single(o => o.Nev == "aktiv");

        Assert.IsType<UresForras>(hrsz.Forras);
        Assert.Equal(DeperszonEljarasok.Egyeb, hrsz.DeperszonEljaras);
        Assert.Equal(new AllandoForras("1"), aktiv.Forras);
    }

    [Theory]
    [InlineData("Szhely")]
    [InlineData("sz-hely")]
    [InlineData("")]
    public void BR06a_ervenytelen_allomanynev_kivetelt_dob(string nev)
    {
        Assert.Throws<ArgumentException>(() => new AllomanyLeiro(nev, new ForrasLeiro("T"), []));
    }

    [Fact]
    public void Ervenytelen_oszlopnev_kivetelt_dob()
    {
        Assert.Throws<ArgumentException>(() => Allomany(OszlopLeiro.Db("Nagybetu", DwhTipus.Azonosito, "X")));
    }

    [Fact]
    public void Ismetlodo_oszlopnev_kivetelt_dob()
    {
        Assert.Throws<ArgumentException>(() => Allomany(
            OszlopLeiro.Db("a", DwhTipus.Azonosito, "A"),
            OszlopLeiro.Db("a", DwhTipus.Azonosito, "B")));
    }

    [Fact]
    public void Kulcsoszlop_csak_adatbazisbol_johet()
    {
        Assert.Throws<ArgumentException>(() => Allomany(OszlopLeiro.Ures("a", DwhTipus.Azonosito) with { ElsodlegesKulcs = true }));
    }

    [Fact]
    public void Deperszonalizalni_csak_adatbazisbol_jovo_mezot_lehet()
    {
        Assert.Throws<ArgumentException>(() => Allomany(
            OszlopLeiro.Allando("a", DwhTipus.Karakteres, "x") with { DeperszonEljaras = DeperszonEljarasok.Egyeb }));
    }

    [Fact]
    public void Ismetlodo_allomanynev_kivetelt_dob()
    {
        var allomany = Allomany(OszlopLeiro.Db("a", DwhTipus.Azonosito, "A"));

        Assert.Throws<ArgumentException>(() => new AdatkorLeiro("proba", 1, [allomany, allomany]));
    }

    [Fact]
    public void Ervenytelen_adatkorkod_kivetelt_dob()
    {
        Assert.Throws<ArgumentException>(() => new AdatkorLeiro("Proba", 1, []));
    }

    [Fact]
    public void Ismeretlen_allomany_kivetelt_dob()
    {
        Assert.Throws<ArgumentException>(() => AdatkorLeirok.Szallas.Allomany("nincs"));
    }

    [Fact]
    public void Deperszonalizalas_nelkuli_allomany_fieldMappingje_ures()
    {
        var allomany = Allomany(OszlopLeiro.Eleje("a", DwhTipus.Azonosito, "A", 2));

        Assert.Equal(string.Empty, allomany.FieldMapping);
        Assert.False(allomany.Deperszonalizalando);
    }

    private static AllomanyLeiro Allomany(params OszlopLeiro[] oszlopok) => new("proba", new ForrasLeiro("Proba"), oszlopok);
}

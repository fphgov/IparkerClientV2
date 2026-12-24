using System.Text;
using Iparker.Dwh.Core.Lanc;

namespace Iparker.Dwh.Core.Tests.Lanc;

/// <summary>
/// A checksum-lánc (BR-21, BR-22, BR-30 – BR-33b, R-11).
/// </summary>
/// <remarks>
/// Az elvárt értékek a spec 3.2.5 referencia-eljárásából valók (BR-33b): az előző checksumot sorvégjel nélkül és a
/// tartalmat egy fájlba írva <c>certutil -hashfile &lt;fájl&gt; MD5</c> (Linuxon <c>md5sum &lt;fájl&gt;</c>),
/// 2026-12-24.
/// </remarks>
public sealed class ChecksumLancTests
{
    private const string AbcMd5 = "900150983cd24fb0d6963f7d28e17f72";

    // Bináris tartalom: gzip-fejléc eleje, 0x00, 0x7F/0x80 határ, 0xFF, sorvégek és egy UTF-8 „á”.
    private static byte[] BinarisTartalom => [0x1F, 0x8B, 0x00, 0x01, 0x7F, 0x80, 0xFF, 0x0A, 0x0D, 0xC3, 0xA1];

    private static byte[] Abc => Encoding.ASCII.GetBytes("abc");

    [Fact]
    public void BR31_BR33_a_lanckezdo_a_spec_szerinti_ertek()
    {
        // Az üres bájtsor MD5-je (RFC 1321); a referencia-vektorok ezzel a szöveggel készültek.
        Assert.Equal("d41d8cd98f00b204e9800998ecf8427e", ChecksumLanc.LancKezdo);
    }

    [Fact]
    public void BR30_BR33b_szoveges_tartalom_a_referencia_eljarassal_egyezik()
    {
        Assert.Equal("1606f8325d4f4fd10bf8fc797134d59e", ChecksumLanc.Szamol(ChecksumLanc.LancKezdo, Abc));
    }

    [Theory]
    [InlineData(AbcMd5, "c82377a7a7825b2ed0d565de4328b16a")]
    [InlineData(ChecksumLanc.LancKezdo, "838379e1c2d4fdba9825ea77ea298af3")]
    public void BR30_BR33b_binaris_tartalom_a_referencia_eljarassal_egyezik(string elozo, string vart)
    {
        Assert.Equal(vart, ChecksumLanc.Szamol(elozo, BinarisTartalom));
    }

    [Fact]
    public void BR30_az_elotag_es_a_tartalom_kozott_nincs_sorvegjel()
    {
        var soremelessel = ChecksumLanc.Szamol(AbcMd5, [(byte)'\n', .. BinarisTartalom]);

        Assert.NotEqual(soremelessel, ChecksumLanc.Szamol(AbcMd5, BinarisTartalom));
        Assert.Equal("c82377a7a7825b2ed0d565de4328b16a", ChecksumLanc.Szamol(AbcMd5, BinarisTartalom));
    }

    [Fact]
    public void BR30_az_eredmeny_kisbetus_hex()
    {
        var checksum = ChecksumLanc.Szamol(ChecksumLanc.LancKezdo, BinarisTartalom);

        Assert.Equal(32, checksum.Length);
        Assert.All(checksum, c => Assert.True(char.IsAsciiHexDigitLower(c)));
    }

    [Fact]
    public void BR32_nem_ures_csomagnal_az_elozo_checksum_az_elotag()
    {
        var eredmeny = ChecksumLanc.Kuldes(AbcMd5, BinarisTartalom, lancUjrainditas: false);

        Assert.Equal("c82377a7a7825b2ed0d565de4328b16a", eredmeny.Dwh);
        Assert.Equal(eredmeny.Dwh, eredmeny.KuldesLog);
    }

    [Fact]
    public void BR33_lancujrainditasnal_a_lanckezdo_az_elotag_akkor_is_ha_van_elozo()
    {
        var eredmeny = ChecksumLanc.Kuldes(AbcMd5, BinarisTartalom, lancUjrainditas: true);

        Assert.Equal("838379e1c2d4fdba9825ea77ea298af3", eredmeny.Dwh);
        Assert.Equal(eredmeny.Dwh, eredmeny.KuldesLog);
    }

    [Fact]
    public void BR31_R11_elozo_nelkul_a_lanckezdo_az_elotag_nem_az_elotag_nelkuli_MD5()
    {
        var eredmeny = ChecksumLanc.Kuldes(null, Abc, lancUjrainditas: false);

        Assert.Equal("1606f8325d4f4fd10bf8fc797134d59e", eredmeny.Dwh);

        // A régi kliens itt előtag nélkül számolt (R-11): MD5("abc").
        Assert.NotEqual(AbcMd5, eredmeny.Dwh);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BR21_BR22_ures_csomagnal_nincs_DWH_checksum_es_a_KuldesLog_az_elozot_kapja(bool lancUjrainditas)
    {
        // A lánc-újraindítás üres csomagra nem hat, mint a régi kliensben (BasePackage.cs).
        var eredmeny = ChecksumLanc.Kuldes(AbcMd5, csomagBajtok: null, lancUjrainditas);

        Assert.Null(eredmeny.Dwh);
        Assert.Equal(AbcMd5, eredmeny.KuldesLog);
    }

    [Fact]
    public void BR22_ures_csomag_utan_a_kovetkezo_csomag_az_ures_kuldes_checksumjabol_folytat()
    {
        var elso = ChecksumLanc.Kuldes(ChecksumLanc.LancKezdo, Abc, lancUjrainditas: false);
        var ures = ChecksumLanc.Kuldes(elso.KuldesLog, csomagBajtok: null, lancUjrainditas: false);
        var kovetkezo = ChecksumLanc.Kuldes(ures.KuldesLog, BinarisTartalom, lancUjrainditas: false);

        Assert.Equal(ChecksumLanc.Szamol(elso.KuldesLog!, BinarisTartalom), kovetkezo.Dwh);
    }

    [Fact]
    public void BR22_ures_csomag_elozo_nelkul_a_KuldesLog_ures_marad()
    {
        // Mint a régi kliensben: az előző érték (itt nincs) öröklődik.
        var eredmeny = ChecksumLanc.Kuldes(null, csomagBajtok: null, lancUjrainditas: false);

        Assert.Null(eredmeny.Dwh);
        Assert.Null(eredmeny.KuldesLog);
    }

    [Theory]
    [InlineData("")]
    [InlineData("900150983cd24fb0d6963f7d28e17f7")]
    [InlineData("900150983cd24fb0d6963f7d28e17f720")]
    [InlineData("900150983CD24FB0D6963F7D28E17F72")]
    [InlineData("900150983cd24fb0d6963f7d28e17f7g")]
    [InlineData("900150983cd24fb0d6963f7d28e17f7 ")]
    public void BR30_ervenytelen_elozo_checksum_elutasitva(string elozo)
    {
        Assert.Throws<ArgumentException>(() => ChecksumLanc.Szamol(elozo, Abc));
        Assert.Throws<ArgumentException>(() => ChecksumLanc.Kuldes(elozo, Abc, lancUjrainditas: false));
        Assert.Throws<ArgumentException>(() => ChecksumLanc.Kuldes(elozo, csomagBajtok: null, lancUjrainditas: false));
    }

    [Fact]
    public void BR30_null_elozo_checksum_a_szamitasnal_elutasitva()
    {
        Assert.Throws<ArgumentNullException>(() => ChecksumLanc.Szamol(null!, Abc));
    }
}

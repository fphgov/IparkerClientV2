using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Tls;

namespace Iparker.Dwh.Core.Tests.Tls;

/// <summary>A tanúsítványadatok rögzítése (BR-65d) és a TLS-hiba jellege (BR-65e).</summary>
public sealed class TlsTests
{
    private static readonly DateTimeOffset _kezdet = new(2026, 12, 21, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _lejarat = new(2027, 6, 30, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void BR65d_a_szoveg_az_alany_kibocsato_gyoker_es_algoritmus()
    {
        var info = new TanusitvanyInfo(
            "CN=*.int-kkszb.gov.hu",
            "CN=e-Szigno RSA OV TLS CA 2026",
            "CN=e-Szigno TLS Root CA 2023",
            "RSA 3072",
            _kezdet,
            _lejarat);

        Assert.Equal(
            "alany: CN=*.int-kkszb.gov.hu; kibocsátó: CN=e-Szigno RSA OV TLS CA 2026; gyökér: CN=e-Szigno TLS Root CA 2023; algoritmus: RSA 3072",
            info.Szoveg());
    }

    [Fact]
    public void BR65d_a_szoveg_legfeljebb_500_karakter()
    {
        var info = new TanusitvanyInfo(new string('a', 600), "k", "g", "RSA 3072", _kezdet, _lejarat);

        Assert.Equal(TanusitvanyInfo.InfoMaxHossz, info.Szoveg().Length);
    }

    [Fact]
    public void BR65e_a_TLS_hiba_hitelesitesi_es_nem_atmeneti()
    {
        var belso = new InvalidOperationException("belső");
        var hiba = new TlsHibaException(TlsHibaOka.NevElteres, "Névhiba", belso);

        Assert.Equal(TlsHibaOka.NevElteres, hiba.Oka);
        Assert.Same(belso, hiba.InnerException);
        Assert.Equal(HibaJelleg.Hitelesites, TlsHibaException.Jelleg);
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(TlsHibaException.Jelleg));
    }

    [Fact]
    public void A_szabvanyos_konstruktorok_ok_nelkul()
    {
        Assert.Null(new TlsHibaException().Oka);
        Assert.Equal("ü", new TlsHibaException("ü").Message);
        Assert.Equal("ü", new TlsHibaException("ü", new InvalidOperationException()).Message);
    }
}

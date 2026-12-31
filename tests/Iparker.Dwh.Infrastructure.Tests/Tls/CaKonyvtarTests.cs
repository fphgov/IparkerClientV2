using System.Security.Cryptography.X509Certificates;
using Iparker.Dwh.Infrastructure.Tls;

namespace Iparker.Dwh.Infrastructure.Tests.Tls;

/// <summary>A CA-könyvtár betöltése (BR-65b, BR-65c): PEM és DER, több tanúsítvány egy fájlban, gyökér és köztes.</summary>
public sealed class CaKonyvtarTests : IDisposable
{
    private readonly DirectoryInfo _mappa = Directory.CreateTempSubdirectory("iparker-ca-");

    public void Dispose() => _mappa.Delete(recursive: true);

    [Fact]
    public void BR65b_PEM_DER_es_tobb_tanusitvany_egy_fajlban()
    {
        using var regiGyoker = TesztCa.Gyoker("Regi gyoker");
        using var ujGyoker = TesztCa.Gyoker("Uj gyoker", ecdsa: true);
        using var koztes = TesztCa.Koztes("Koztes", ujGyoker, ecdsa: true);

        Ir("a_regi.crt", regiGyoker.ExportCertificatePem());
        File.WriteAllBytes(Path.Combine(_mappa.FullName, "b_uj.cer"), ujGyoker.RawData);
        Ir("c_lanc.PEM", koztes.ExportCertificatePem() + "\n" + ujGyoker.ExportCertificatePem());
        Ir("olvass_el.txt", "nem tanúsítvány");

        var ca = CaKonyvtar.Betolt(_mappa.FullName);

        Assert.Equal(["a_regi.crt", "b_uj.cer", "c_lanc.PEM"], ca.BetoltottFajlok);
        Assert.Equal(["olvass_el.txt"], ca.KihagyottFajlok);
        Assert.Equal(3, ca.Gyokerek.Count);
        Assert.Equal(koztes.Thumbprint, Assert.Single(ca.Koztesek).Thumbprint);
    }

    [Fact]
    public void BR65b_nem_letezo_konyvtar_hiba()
    {
        var hiba = Assert.Throws<InvalidOperationException>(
            () => CaKonyvtar.Betolt(Path.Combine(_mappa.FullName, "nincs")));

        Assert.Contains("nem létezik", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65b_ures_konyvtar_hiba()
    {
        Ir("leiras.txt", "x");

        var hiba = Assert.Throws<InvalidOperationException>(() => CaKonyvtar.Betolt(_mappa.FullName));

        Assert.Contains("nincs tanúsítványfájl", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65b_csak_koztes_tanusitvany_hiba()
    {
        using var gyoker = TesztCa.Gyoker("Gyoker");
        using var koztes = TesztCa.Koztes("Koztes", gyoker);
        Ir("koztes.crt", koztes.ExportCertificatePem());

        var hiba = Assert.Throws<InvalidOperationException>(() => CaKonyvtar.Betolt(_mappa.FullName));

        Assert.Contains("nincs gyökértanúsítvány", hiba.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65b_olvashatatlan_fajl_hiba_a_fajl_nevevel()
    {
        Ir("hibas.crt", "nem tanúsítvány");

        var hiba = Assert.Throws<InvalidOperationException>(() => CaKonyvtar.Betolt(_mappa.FullName));

        Assert.Contains("hibas.crt", hiba.Message, StringComparison.Ordinal);
    }

    private void Ir(string nev, string tartalom) => File.WriteAllText(Path.Combine(_mappa.FullName, nev), tartalom);
}

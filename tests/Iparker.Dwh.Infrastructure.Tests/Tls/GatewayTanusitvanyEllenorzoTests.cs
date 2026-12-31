using System.Net;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using Iparker.Dwh.Core.Hibakezeles;
using Iparker.Dwh.Core.Tls;
using Iparker.Dwh.Infrastructure.Tls;

namespace Iparker.Dwh.Infrastructure.Tests.Tls;

/// <summary>
/// A gateway tanúsítványának ellenőrzése saját CA-val (BR-65a – BR-65e, NFR-12, R-05): elfogad, idegen gyökeret
/// elutasít, és az üzenet megnevezi az okot.
/// </summary>
public sealed class GatewayTanusitvanyEllenorzoTests : IDisposable
{
    private const string Host = "gw.teszt.local";

    private readonly DirectoryInfo _mappa = Directory.CreateTempSubdirectory("iparker-tls-");
    private readonly X509Certificate2 _gyoker = TesztCa.Gyoker("Teszt Root CA 2026");
    private readonly X509Certificate2 _koztes;
    private readonly X509Certificate2 _level;

    public GatewayTanusitvanyEllenorzoTests()
    {
        _koztes = TesztCa.Koztes("Teszt RSA TLS CA 2026", _gyoker);
        _level = TesztCa.Level(Host, _koztes);
    }

    public void Dispose()
    {
        _level.Dispose();
        _koztes.Dispose();
        _gyoker.Dispose();
        _mappa.Delete(recursive: true);
    }

    [Fact]
    public void BR65a_RSA_lanc_a_konyvtar_gyokerevel_elfogadott_es_az_adatok_rogzithetok()
    {
        var eredmeny = Ellenorzo(_gyoker, _koztes).Ellenoriz(_level, null, SslPolicyErrors.None, Host);

        var info = Assert.IsType<TlsEllenorzes.Ervenyes>(eredmeny).Info;
        Assert.Equal(_level.Subject, info.Alany);
        Assert.Equal(_koztes.Subject, info.Kibocsato);
        Assert.Equal(_gyoker.Subject, info.Gyoker);
        Assert.Equal("RSA 2048", info.Algoritmus);
        Assert.Equal(TesztCa.Veg, info.Lejarat);
        Assert.Equal(TesztCa.Kezdet, info.ErvenyesTol);
        Assert.Contains("gyökér: CN=Teszt Root CA 2026", info.Szoveg(), StringComparison.Ordinal);
    }

    [Fact]
    public void BR65a_ECDSA_lanc_is_elfogadott()
    {
        using var gyoker = TesztCa.Gyoker("ECC Root", ecdsa: true);
        using var koztes = TesztCa.Koztes("ECC TLS CA", gyoker, ecdsa: true);
        using var level = TesztCa.Level(Host, koztes, ecdsa: true);

        var eredmeny = Ellenorzo(gyoker, koztes).Ellenoriz(level, null, SslPolicyErrors.None, Host);

        Assert.Equal("ECDSA 256", Assert.IsType<TlsEllenorzes.Ervenyes>(eredmeny).Info.Algoritmus);
    }

    [Fact]
    public void BR65a_a_szerver_altal_kuldott_koztes_is_felhasznalhato()
    {
        using var kapott = new X509Chain();
        kapott.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kapott.ChainPolicy.CustomTrustStore.Add(_gyoker);
        kapott.ChainPolicy.ExtraStore.Add(_koztes);
        kapott.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kapott.Build(_level);

        var eredmeny = Ellenorzo(_gyoker).Ellenoriz(_level, kapott, SslPolicyErrors.RemoteCertificateChainErrors, Host);

        Assert.IsType<TlsEllenorzes.Ervenyes>(eredmeny);
    }

    [Fact]
    public void BR65b_ket_gyoker_egyszerre_a_regi_es_az_uj_lanc_is_elfogadott()
    {
        using var ujGyoker = TesztCa.Gyoker("Uj Root CA 2027", ecdsa: true);
        using var ujKoztes = TesztCa.Koztes("Uj TLS CA 2027", ujGyoker, ecdsa: true);
        using var ujLevel = TesztCa.Level(Host, ujKoztes, ecdsa: true);
        var ellenorzo = Ellenorzo(_gyoker, _koztes, ujGyoker, ujKoztes);

        Assert.IsType<TlsEllenorzes.Ervenyes>(ellenorzo.Ellenoriz(_level, null, SslPolicyErrors.None, Host));
        Assert.IsType<TlsEllenorzes.Ervenyes>(ellenorzo.Ellenoriz(ujLevel, null, SslPolicyErrors.None, Host));
    }

    [Fact]
    public void BR65e_idegen_gyoker_elutasitva_es_az_uzenet_megnevezi_a_gyokeret()
    {
        using var idegenGyoker = TesztCa.Gyoker("e-Szigno RSA TLS Root CA 2025");
        using var idegenKoztes = TesztCa.Koztes("e-Szigno RSA OV TLS CA 2026", idegenGyoker);
        using var idegenLevel = TesztCa.Level(Host, idegenKoztes);

        // A szerver a teljes láncot küldi, a gyökérrel együtt: ez sem tehet megbízhatóvá egy ismeretlen gyökeret.
        using var kapott = new X509Chain();
        kapott.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        kapott.ChainPolicy.CustomTrustStore.Add(idegenGyoker);
        kapott.ChainPolicy.ExtraStore.Add(idegenKoztes);
        kapott.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
        kapott.Build(idegenLevel);

        var eredmeny = Ellenorzo(_gyoker, _koztes)
            .Ellenoriz(idegenLevel, kapott, SslPolicyErrors.RemoteCertificateChainErrors, Host);

        var hiba = Assert.IsType<TlsEllenorzes.Hibas>(eredmeny);
        Assert.Equal(TlsHibaOka.IsmeretlenGyoker, hiba.Oka);
        Assert.Contains("Ismeretlen gyökér", hiba.Uzenet, StringComparison.Ordinal);
        Assert.Contains("e-Szigno RSA TLS Root CA 2025", hiba.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65e_hianyzo_koztes_eseten_ismeretlen_gyoker_a_koztes_kibocsatojaval()
    {
        var eredmeny = Ellenorzo(_gyoker).Ellenoriz(_level, null, SslPolicyErrors.None, Host);

        var hiba = Assert.IsType<TlsEllenorzes.Hibas>(eredmeny);
        Assert.Equal(TlsHibaOka.IsmeretlenGyoker, hiba.Oka);
        Assert.Contains("Teszt RSA TLS CA 2026", hiba.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65b_a_rendszer_trust_store_ja_nem_szamit()
    {
        using var tar = new X509Store(StoreName.Root, StoreLocation.LocalMachine);
        tar.Open(OpenFlags.ReadOnly);
        var rendszerGyoker = tar.Certificates
            .FirstOrDefault(c => c.SubjectName.RawData.AsSpan().SequenceEqual(c.IssuerName.RawData)
                && c.NotBefore < TesztCa.Most.UtcDateTime && c.NotAfter > TesztCa.Most.UtcDateTime);
        Assert.NotNull(rendszerGyoker);

        var eredmeny = Ellenorzo(_gyoker).Ellenoriz(rendszerGyoker, null, SslPolicyErrors.None, Host);

        Assert.NotEqual(typeof(TlsEllenorzes.Ervenyes), eredmeny.GetType());
    }

    [Fact]
    public void BR65e_nevhiba_megnevezi_a_hostot()
    {
        var eredmeny = Ellenorzo(_gyoker, _koztes)
            .Ellenoriz(_level, null, SslPolicyErrors.RemoteCertificateNameMismatch, "gw.masik.local");

        var hiba = Assert.IsType<TlsEllenorzes.Hibas>(eredmeny);
        Assert.Equal(TlsHibaOka.NevElteres, hiba.Oka);
        Assert.Contains("gw.masik.local", hiba.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65e_lejart_tanusitvany_megnevezi_az_ervenyesseget()
    {
        using var lejart = TesztCa.Level(
            Host,
            _koztes,
            kezdet: TesztCa.Kezdet,
            veg: new DateTimeOffset(2026, 6, 30, 0, 0, 0, TimeSpan.Zero));

        var eredmeny = Ellenorzo(_gyoker, _koztes).Ellenoriz(lejart, null, SslPolicyErrors.None, Host);

        var hiba = Assert.IsType<TlsEllenorzes.Hibas>(eredmeny);
        Assert.Equal(TlsHibaOka.Lejart, hiba.Oka);
        Assert.Contains("2026-06-30", hiba.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65e_az_ellenorzes_ideje_a_TimeProviderbol_jon()
    {
        var kesobb = new GatewayTanusitvanyEllenorzo(
            Konyvtar(_gyoker, _koztes),
            new RogzitettIdo(new DateTimeOffset(2027, 7, 1, 0, 0, 0, TimeSpan.Zero)));

        var hiba = Assert.IsType<TlsEllenorzes.Hibas>(kesobb.Ellenoriz(_level, null, SslPolicyErrors.None, Host));

        Assert.Equal(TlsHibaOka.Lejart, hiba.Oka);
    }

    [Fact]
    public void BR65e_nincs_tanusitvany()
    {
        var eredmeny = Ellenorzo(_gyoker).Ellenoriz(null, null, SslPolicyErrors.RemoteCertificateNotAvailable, Host);

        Assert.Equal(TlsHibaOka.NincsTanusitvany, Assert.IsType<TlsEllenorzes.Hibas>(eredmeny).Oka);
    }

    [Fact]
    public void BR65e_nem_szerver_hitelesitesre_szolo_tanusitvany_egyeb_lanchiba()
    {
        // Csak kliens-hitelesítésre szóló tanúsítvány (clientAuth EKU): a lánc rendben, de a felhasználás nem.
        using var kliensTanusitvany = TesztCa.Level(Host, _koztes, eku: "1.3.6.1.5.5.7.3.2");

        var eredmeny = Ellenorzo(_gyoker, _koztes).Ellenoriz(kliensTanusitvany, null, SslPolicyErrors.None, Host);

        var hiba = Assert.IsType<TlsEllenorzes.Hibas>(eredmeny);
        Assert.Equal(TlsHibaOka.EgyebLanc, hiba.Oka);
        Assert.Contains("NotValidForUsage", hiba.Uzenet, StringComparison.Ordinal);
    }

    [Fact]
    public void BR65e_a_hiba_nem_atmeneti_hitelesitesi_hiba()
    {
        var hiba = new TlsEllenorzes.Hibas(TlsHibaOka.IsmeretlenGyoker, "Ismeretlen gyökér: X").Kivetel();

        Assert.Equal(TlsHibaOka.IsmeretlenGyoker, hiba.Oka);
        Assert.Equal("Ismeretlen gyökér: X", hiba.Message);
        Assert.Equal(HibaOsztaly.NemAtmeneti, HibaOsztalyozas.Osztalyoz(TlsHibaException.Jelleg));
    }

    [Fact]
    public async Task BR65_valodi_TLS_kezfogas_elfogadott_lanccal_es_az_eredmeny_rogzitett()
    {
        var ellenorzo = Ellenorzo(_gyoker, _koztes);

        await Kezfogas(ellenorzo, TesztCa.Szervernek(_level), Host);

        Assert.IsType<TlsEllenorzes.Ervenyes>(ellenorzo.UtolsoEredmeny);
    }

    [Fact]
    public async Task BR65e_valodi_TLS_kezfogas_idegen_gyokerrel_elutasitva()
    {
        using var idegenGyoker = TesztCa.Gyoker("Idegen Root");
        using var idegenLevel = TesztCa.Level(Host, idegenGyoker);
        var ellenorzo = Ellenorzo(_gyoker, _koztes);

        await Assert.ThrowsAsync<AuthenticationException>(
            () => Kezfogas(ellenorzo, TesztCa.Szervernek(idegenLevel), Host));

        Assert.Equal(TlsHibaOka.IsmeretlenGyoker, Assert.IsType<TlsEllenorzes.Hibas>(ellenorzo.UtolsoEredmeny).Oka);
    }

    [Fact]
    public async Task BR65e_valodi_TLS_kezfogas_mas_hostra_nevhiba()
    {
        var ellenorzo = Ellenorzo(_gyoker, _koztes);

        await Assert.ThrowsAsync<AuthenticationException>(
            () => Kezfogas(ellenorzo, TesztCa.Szervernek(_level), "gw.masik.local"));

        Assert.Equal(TlsHibaOka.NevElteres, Assert.IsType<TlsEllenorzes.Hibas>(ellenorzo.UtolsoEredmeny).Oka);
    }

    [Fact]
    public void A_HttpCallback_a_keres_hostjat_hasznalja()
    {
        var ellenorzo = Ellenorzo(_gyoker, _koztes);
        using var keres = new HttpRequestMessage(HttpMethod.Post, "https://gw.masik.local/x");

        Assert.False(ellenorzo.HttpCallback(keres, _level, null, SslPolicyErrors.RemoteCertificateNameMismatch));
        Assert.Contains("gw.masik.local", Assert.IsType<TlsEllenorzes.Hibas>(ellenorzo.UtolsoEredmeny).Uzenet, StringComparison.Ordinal);
        Assert.True(ellenorzo.HttpCallback(keres, _level, null, SslPolicyErrors.None));
    }

    private static async Task Kezfogas(GatewayTanusitvanyEllenorzo ellenorzo, X509Certificate2 szerverTanusitvany, string host)
    {
        var ct = TestContext.Current.CancellationToken;
        using var _ = szerverTanusitvany;
        using var figyelo = new TcpListener(IPAddress.Loopback, 0);
        figyelo.Start();
        var port = ((IPEndPoint)figyelo.LocalEndpoint).Port;

        var szerver = Task.Run(
            async () =>
            {
                using var kapcsolat = await figyelo.AcceptTcpClientAsync(ct);
                await using var ssl = new SslStream(kapcsolat.GetStream());
                try
                {
                    await ssl.AuthenticateAsServerAsync(
                        new SslServerAuthenticationOptions { ServerCertificate = szerverTanusitvany },
                        ct);
                }
                catch (AuthenticationException)
                {
                    // A kliens elutasította: a szerver oldalon ez várt.
                }
                catch (IOException)
                {
                    // A kliens bontotta a kapcsolatot az elutasítás után.
                }
            },
            ct);

        try
        {
            using var kliens = new TcpClient();
            await kliens.ConnectAsync(IPAddress.Loopback, port, ct);
            await using var ssl = new SslStream(kliens.GetStream());
            await ssl.AuthenticateAsClientAsync(
                new SslClientAuthenticationOptions
                {
                    TargetHost = host,
                    RemoteCertificateValidationCallback = ellenorzo.SslCallback(host),
                },
                ct);
        }
        finally
        {
            await szerver;
        }
    }

    private GatewayTanusitvanyEllenorzo Ellenorzo(params X509Certificate2[] tanusitvanyok) =>
        new(Konyvtar(tanusitvanyok), new RogzitettIdo(TesztCa.Most));

    private CaKonyvtar Konyvtar(params X509Certificate2[] tanusitvanyok)
    {
        var mappa = _mappa.CreateSubdirectory(Guid.NewGuid().ToString("N"));
        for (var i = 0; i < tanusitvanyok.Length; i++)
        {
            File.WriteAllText(Path.Combine(mappa.FullName, $"ca{i}.crt"), tanusitvanyok[i].ExportCertificatePem());
        }

        return CaKonyvtar.Betolt(mappa.FullName);
    }
}

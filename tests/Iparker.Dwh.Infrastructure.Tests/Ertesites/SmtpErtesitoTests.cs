using System.Text;
using System.Text.RegularExpressions;
using Iparker.Dwh.Core.Ertesites;
using Iparker.Dwh.Infrastructure.Ertesites;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>
/// Az SMTP-értesítő (SPEC 7.4) kamu relay ellen, Docker nélkül. A fő követelmény a hibatűrés: elérhetetlen, elutasító vagy
/// néma relay mellett sem dob kivételt (NFR-23, R-20).
/// </summary>
public sealed partial class SmtpErtesitoTests
{
    private const string Targy = "IPARKER adatküldési hiba – szállás";
    private const string Szoveg = "Küldésazonosító: 10145\nÁllapot: 60 (Sikertelen feltöltés)";

    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task NFR23_R20_elerhetetlen_SMTP_mellett_Sikertelen_es_nem_dob()
    {
        var logger = new ListaLogger<SmtpErtesito>();
        var ertesito = new SmtpErtesito(Beallitasok(KamuSmtpSzerver.ZartPort()), logger);

        var eredmeny = await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), Ct);

        Assert.Equal(ErtesitesKimenet.Sikertelen, eredmeny.Kimenet);
        Assert.StartsWith("kapcsolódási hiba", eredmeny.Ok, StringComparison.Ordinal);
        var bejegyzes = Assert.Single(logger.Bejegyzesek);
        Assert.Equal(LogLevel.Error, bejegyzes.Szint);
        Assert.Equal(ErtesitesEsemenyek.Sikertelen, bejegyzes.Esemeny.Id);
        Assert.NotNull(bejegyzes.Kivetel);
    }

    [Fact]
    public async Task NFR23_nem_valaszolo_SMTP_az_idokorlat_utan_Sikertelen()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.Hallgat);
        var logger = new ListaLogger<SmtpErtesito>();
        var ertesito = new SmtpErtesito(Beallitasok(szerver.Port), logger, TimeSpan.FromMilliseconds(500));

        var eredmeny = await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), Ct);

        Assert.Equal(ErtesitesEredmeny.Sikertelen("időtúllépés (0.5 mp)"), eredmeny);
        Assert.Equal(ErtesitesEsemenyek.Sikertelen, Assert.Single(logger.Bejegyzesek).Esemeny.Id);
    }

    [Fact]
    public async Task NFR23_elutasito_SMTP_eseten_Sikertelen()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.CimzettetElutasit);
        var logger = new ListaLogger<SmtpErtesito>();
        var ertesito = new SmtpErtesito(Beallitasok(szerver.Port), logger);

        var eredmeny = await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), Ct);

        Assert.Equal(ErtesitesEredmeny.Sikertelen("SMTP-hiba: címzett elutasítva (MailboxUnavailable)"), eredmeny);
        Assert.Empty(szerver.Levelek);
    }

    [Fact]
    public async Task NFR23_egyetlen_elutasitott_cimzett_eseten_Sikertelen()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.CimzettetElutasit);
        var beallitasok = new ErtesitesBeallitasok("127.0.0.1", szerver.Port, "iparker@pelda.test", ["uzem1@pelda.test"], []);
        var ertesito = new SmtpErtesito(beallitasok, new ListaLogger<SmtpErtesito>());

        var eredmeny = await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), Ct);

        Assert.Equal(ErtesitesEredmeny.Sikertelen("SMTP-hiba: címzett elutasítva (MailboxUnavailable)"), eredmeny);
    }

    [Fact]
    public void Az_alap_idokorlat_a_regi_klienssel_azonos_15_mp()
    {
        Assert.Equal(TimeSpan.FromSeconds(15), SmtpErtesito.AlapIdokorlat);
    }

    [Fact]
    public async Task A_level_a_feladotol_a_csoportok_cimeire_UTF8_targgyal_es_szoveggel_megy()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.Elfogad);
        var logger = new ListaLogger<SmtpErtesito>();
        var ertesito = new SmtpErtesito(Beallitasok(szerver.Port), logger);

        var eredmeny = await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Szakrendszergazda, ErtesitesCimzett.Uzemelteto), Ct);

        Assert.Equal(ErtesitesEredmeny.Elkuldve, eredmeny);
        var level = Assert.Single(szerver.Levelek);
        Assert.Equal("iparker@pelda.test", level.Felado);

        // A közös cím csak egyszer kap levelet.
        Assert.Equal(["uzem1@pelda.test", "kozos@pelda.test", "szakrg@pelda.test"], level.Cimzettek);
        Assert.Equal(Targy, TargyKiolvas(level.Adat));
        Assert.Equal(Szoveg, SzovegKiolvas(level.Adat));

        var bejegyzes = Assert.Single(logger.Bejegyzesek);
        Assert.Equal(LogLevel.Debug, bejegyzes.Szint);
        Assert.Equal(ErtesitesEsemenyek.Elkuldve, bejegyzes.Esemeny.Id);
    }

    [Fact]
    public async Task Csak_a_kert_csoport_kap_levelet()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.Elfogad);
        var ertesito = new SmtpErtesito(Beallitasok(szerver.Port), new ListaLogger<SmtpErtesito>());

        await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Szakrendszergazda), Ct);

        Assert.Equal(["szakrg@pelda.test", "KOZOS@pelda.test"], Assert.Single(szerver.Levelek).Cimzettek);
    }

    [Fact]
    public async Task Cim_nelkuli_csoportnal_NincsCimzett_es_kapcsolat_sem_megy()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.Elfogad);
        var logger = new ListaLogger<SmtpErtesito>();
        var beallitasok = new ErtesitesBeallitasok("127.0.0.1", szerver.Port, "iparker@pelda.test", [], ["szakrg@pelda.test"]);
        var ertesito = new SmtpErtesito(beallitasok, logger);

        var eredmeny = await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), Ct);

        Assert.Equal(ErtesitesEredmeny.NincsCimzett, eredmeny);
        Assert.Equal(0, szerver.Kapcsolatok);
        var bejegyzes = Assert.Single(logger.Bejegyzesek);
        Assert.Equal(LogLevel.Warning, bejegyzes.Szint);
        Assert.Equal(ErtesitesEsemenyek.NincsCimzett, bejegyzes.Esemeny.Id);
    }

    [Fact]
    public async Task A_hivo_megszakitasa_kivetelt_dob()
    {
        await using var szerver = new KamuSmtpSzerver(KamuSmtpMod.Hallgat);
        var ertesito = new SmtpErtesito(Beallitasok(szerver.Port), new ListaLogger<SmtpErtesito>(), TimeSpan.FromSeconds(30));
        using var megszakitas = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        megszakitas.CancelAfter(TimeSpan.FromMilliseconds(300));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), megszakitas.Token));
    }

    [Fact]
    public async Task NFR30_a_naplo_nem_tartalmazza_a_targyat_es_a_szoveget()
    {
        var logger = new ListaLogger<SmtpErtesito>();
        var ertesito = new SmtpErtesito(Beallitasok(KamuSmtpSzerver.ZartPort()), logger);

        await ertesito.KuldAsync(Uzenet(ErtesitesCimzett.Uzemelteto), Ct);

        var uzenet = Assert.Single(logger.Bejegyzesek).Uzenet;
        Assert.DoesNotContain("10145", uzenet, StringComparison.Ordinal);
        Assert.DoesNotContain("szállás", uzenet, StringComparison.Ordinal);
        Assert.Contains("Uzemelteto", uzenet, StringComparison.Ordinal);
    }

    private static ErtesitesBeallitasok Beallitasok(int port) => new(
        "127.0.0.1",
        port,
        "iparker@pelda.test",
        ["uzem1@pelda.test", "kozos@pelda.test"],
        ["szakrg@pelda.test", "KOZOS@pelda.test"]);

    private static ErtesitesUzenet Uzenet(params ErtesitesCimzett[] cimzettek) => new(Targy, Szoveg, cimzettek);

    // A Subject fejléc (esetleg több sorra tördelt) =?utf-8?B?...?= kódolt szavai.
    private static string TargyKiolvas(string adat)
    {
        var fejlec = FejlecRegex().Match(adat);
        Assert.True(fejlec.Success, "Nincs Subject fejléc.");
        var szavak = KodoltSzoRegex().Matches(fejlec.Groups[1].Value);
        Assert.NotEmpty(szavak);
        return string.Concat(szavak.Select(sz => Encoding.UTF8.GetString(Convert.FromBase64String(sz.Groups[1].Value))));
    }

    // A törzs base64 a fejlécek utáni üres sortól.
    private static string SzovegKiolvas(string adat)
    {
        Assert.Contains("Content-Transfer-Encoding: base64", adat, StringComparison.OrdinalIgnoreCase);
        var torzs = adat[(adat.IndexOf("\n\n", StringComparison.Ordinal) + 2)..];
        return Encoding.UTF8.GetString(Convert.FromBase64String(torzs.Replace("\n", string.Empty, StringComparison.Ordinal)));
    }

    [GeneratedRegex(@"^Subject: (.*(?:\n[ \t].*)*)", RegexOptions.Multiline)]
    private static partial Regex FejlecRegex();

    [GeneratedRegex(@"=\?utf-8\?B\?([^?]*)\?=", RegexOptions.IgnoreCase)]
    private static partial Regex KodoltSzoRegex();
}

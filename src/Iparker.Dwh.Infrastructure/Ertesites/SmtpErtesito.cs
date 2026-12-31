using System.Globalization;
using System.Net.Mail;
using System.Net.Mime;
using System.Net.Sockets;
using System.Text;
using Iparker.Dwh.Core.Ertesites;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Infrastructure.Ertesites;

/// <summary>
/// Értesítő levél a belső relayen (SPEC 7.4): <see cref="SmtpClient"/>, hálózati kézbesítés, hitelesítés és TLS nélkül, mint
/// a régi kliensben. Hibatűrő (NFR-23, R-20): a hívó megszakításán kívül semmilyen hiba nem jut ki, az eredmény
/// <see cref="ErtesitesKimenet.Sikertelen"/>, és a hiba naplózódik.
/// </summary>
public sealed partial class SmtpErtesito : IErtesito
{
    /// <summary>Egy küldés időkorlátja, a régi klienssel azonosan (15 mp).</summary>
    public static readonly TimeSpan AlapIdokorlat = TimeSpan.FromSeconds(15);

    private readonly ErtesitesBeallitasok _beallitasok;
    private readonly ILogger<SmtpErtesito> _logger;
    private readonly TimeSpan _idokorlat;

    public SmtpErtesito(ErtesitesBeallitasok beallitasok, ILogger<SmtpErtesito> logger)
        : this(beallitasok, logger, AlapIdokorlat)
    {
    }

    /// <summary>A tesztek rövidebb időkorlátja miatt.</summary>
    internal SmtpErtesito(ErtesitesBeallitasok beallitasok, ILogger<SmtpErtesito> logger, TimeSpan idokorlat)
    {
        ArgumentNullException.ThrowIfNull(beallitasok);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(idokorlat, TimeSpan.Zero);
        _beallitasok = beallitasok;
        _logger = logger;
        _idokorlat = idokorlat;
    }

    public async Task<ErtesitesEredmeny> KuldAsync(ErtesitesUzenet uzenet, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(uzenet);
        cancellationToken.ThrowIfCancellationRequested();

        var csoportok = string.Join(", ", uzenet.Cimzettek);
        var cimek = _beallitasok.Cimek(uzenet.Cimzettek);
        if (cimek.Count == 0)
        {
            NincsCimzettNaplo(csoportok);
            return ErtesitesEredmeny.NincsCimzett;
        }

        // A SendMailAsync nem veszi figyelembe a SmtpClient.Timeout-ot, ezért az időkorlát megszakítással érvényesül.
        using var idokorlat = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        idokorlat.CancelAfter(_idokorlat);

        try
        {
            using var level = Level(uzenet, cimek);
            using var kliens = new SmtpClient(_beallitasok.Host, _beallitasok.Port)
            {
                DeliveryMethod = SmtpDeliveryMethod.Network,
                UseDefaultCredentials = false,
                EnableSsl = false,
            };

            await kliens.SendMailAsync(level, idokorlat.Token).ConfigureAwait(false);

            ElkuldveNaplo(csoportok, cimek.Count);
            return ErtesitesEredmeny.Elkuldve;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException ex)
        {
            var ok = string.Create(CultureInfo.InvariantCulture, $"időtúllépés ({_idokorlat.TotalSeconds:0.###} mp)");
            SikertelenNaplo(ex, csoportok, _beallitasok.Host, _beallitasok.Port, ok);
            return ErtesitesEredmeny.Sikertelen(ok);
        }
#pragma warning disable CA1031 // NFR-23, R-20: a mellékes szolgáltatás semmilyen hibája nem szakíthatja meg a küldést.
        catch (Exception ex)
#pragma warning restore CA1031
        {
            var ok = Ok(ex);
            SikertelenNaplo(ex, csoportok, _beallitasok.Host, _beallitasok.Port, ok);
            return ErtesitesEredmeny.Sikertelen(ok);
        }
    }

    // Az ok rövid, cím és tartalom nélküli leírás (a felület Rendszer oldala is mutathatja); a részletek a naplóban.
    private static string Ok(Exception ex) => ex switch
    {
        SmtpFailedRecipientsException { InnerExceptions: [var elso, ..] } => $"SMTP-hiba: címzett elutasítva ({elso.StatusCode})",
        SmtpFailedRecipientException f => $"SMTP-hiba: címzett elutasítva ({f.StatusCode})",
        SmtpException { InnerException: SocketException s } => $"kapcsolódási hiba: {s.SocketErrorCode}",
        SmtpException { InnerException: IOException } => "kapcsolódási hiba: a kapcsolat megszakadt",
        SmtpException s => $"SMTP-hiba: {s.StatusCode}",
        _ => $"váratlan hiba: {ex.GetType().Name}",
    };

    private MailMessage Level(ErtesitesUzenet uzenet, IReadOnlyList<string> cimek)
    {
        var level = new MailMessage
        {
            From = new MailAddress(_beallitasok.Felado),
            Subject = uzenet.Targy,
            SubjectEncoding = Encoding.UTF8,
            Body = uzenet.Szoveg,
            BodyEncoding = Encoding.UTF8,
            BodyTransferEncoding = TransferEncoding.Base64,
            IsBodyHtml = false,
        };

        foreach (var cim in cimek)
        {
            level.To.Add(cim);
        }

        return level;
    }

    [LoggerMessage(
        EventId = ErtesitesEsemenyek.Sikertelen,
        Level = LogLevel.Error,
        Message = "Az értesítés nem ment ki ({Cimzettek}) a {SmtpHost}:{SmtpPort} relayen: {Ok}. A küldés ettől folytatódik (NFR-23).")]
    private partial void SikertelenNaplo(Exception ex, string cimzettek, string smtpHost, int smtpPort, string ok);

    [LoggerMessage(
        EventId = ErtesitesEsemenyek.NincsCimzett,
        Level = LogLevel.Warning,
        Message = "Az értesítés nem ment ki: a csoportokhoz ({Cimzettek}) nincs beállított cím.")]
    private partial void NincsCimzettNaplo(string cimzettek);

    [LoggerMessage(
        EventId = ErtesitesEsemenyek.Elkuldve,
        Level = LogLevel.Debug,
        Message = "Az értesítés kiment ({Cimzettek}, {CimDarab} cím).")]
    private partial void ElkuldveNaplo(string cimzettek, int cimDarab);
}

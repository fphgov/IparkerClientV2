using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>
/// Minimális SMTP-szerver loopbacken a tesztekhez (SPEC 15.4): a valódi relay helyett, csomag és Docker nélkül. Csak azt
/// a párbeszédet ismeri, amit a <c>SmtpClient</c> hitelesítés és TLS nélkül folytat.
/// </summary>
internal sealed class KamuSmtpSzerver : IAsyncDisposable
{
    private readonly TcpListener _figyelo = new(IPAddress.Loopback, 0);
    private readonly KamuSmtpMod _mod;
    private readonly CancellationTokenSource _leallitas = new();
    private readonly List<KamuLevel> _levelek = [];
    private readonly Task _fut;
    private int _kapcsolatok;

    public KamuSmtpSzerver(KamuSmtpMod mod)
    {
        _mod = mod;
        _figyelo.Start();
        Port = ((IPEndPoint)_figyelo.LocalEndpoint).Port;
        _fut = Task.Run(FogadAsync);
    }

    public int Port { get; }

    public int Kapcsolatok => Volatile.Read(ref _kapcsolatok);

    public IReadOnlyList<KamuLevel> Levelek
    {
        get
        {
            lock (_levelek)
            {
                return [.. _levelek];
            }
        }
    }

    /// <summary>Egy szabad, de nem figyelt port: oda a kapcsolódás elutasítódik.</summary>
    public static int ZartPort()
    {
        var figyelo = new TcpListener(IPAddress.Loopback, 0);
        figyelo.Start();
        var port = ((IPEndPoint)figyelo.LocalEndpoint).Port;
        figyelo.Stop();
        return port;
    }

    public async ValueTask DisposeAsync()
    {
        await _leallitas.CancelAsync();
        _figyelo.Stop();
        try
        {
            await _fut;
        }
        catch (OperationCanceledException)
        {
            // A leállítás várt kimenete.
        }

        _leallitas.Dispose();
    }

    private static string Cim(string sor)
    {
        var eleje = sor.IndexOf('<', StringComparison.Ordinal);
        var vege = sor.IndexOf('>', StringComparison.Ordinal);
        return eleje >= 0 && vege > eleje ? sor[(eleje + 1)..vege] : string.Empty;
    }

    private async Task FogadAsync()
    {
        while (!_leallitas.IsCancellationRequested)
        {
            TcpClient kliens;
            try
            {
                kliens = await _figyelo.AcceptTcpClientAsync(_leallitas.Token);
            }
            catch (Exception ex) when (ex is OperationCanceledException or SocketException or ObjectDisposedException)
            {
                return;
            }

            Interlocked.Increment(ref _kapcsolatok);
            _ = Task.Run(() => KiszolgalAsync(kliens));
        }
    }

    private async Task KiszolgalAsync(TcpClient kliens)
    {
        using (kliens)
        {
            try
            {
                if (_mod == KamuSmtpMod.Hallgat)
                {
                    await Task.Delay(Timeout.Infinite, _leallitas.Token);
                    return;
                }

                var ct = _leallitas.Token;
                var folyam = kliens.GetStream();
                using var olvaso = new StreamReader(folyam, Encoding.ASCII);
                var iro = new StreamWriter(folyam, Encoding.ASCII) { NewLine = "\r\n", AutoFlush = true };
                await using (iro)
                {
                    await iro.WriteLineAsync("220 kamu ESMTP");
                    string? felado = null;
                    var cimzettek = new List<string>();

                    while (await olvaso.ReadLineAsync(ct) is { } sor)
                    {
                        var parancs = sor.Length >= 4 ? sor[..4].ToUpperInvariant() : sor.ToUpperInvariant();
                        switch (parancs)
                        {
                            case "EHLO":
                            case "HELO":
                                await iro.WriteLineAsync("250 kamu");
                                break;
                            case "MAIL":
                                felado = Cim(sor);
                                await iro.WriteLineAsync("250 OK");
                                break;
                            case "RCPT":
                                if (_mod == KamuSmtpMod.CimzettetElutasit)
                                {
                                    await iro.WriteLineAsync("550 5.1.1 Mailbox unavailable");
                                }
                                else
                                {
                                    cimzettek.Add(Cim(sor));
                                    await iro.WriteLineAsync("250 OK");
                                }

                                break;
                            case "DATA":
                                await iro.WriteLineAsync("354 Start mail input");
                                var adat = new StringBuilder();
                                while (await olvaso.ReadLineAsync(ct) is { } adatSor && adatSor != ".")
                                {
                                    adat.Append(adatSor).Append('\n');
                                }

                                lock (_levelek)
                                {
                                    _levelek.Add(new KamuLevel(felado ?? string.Empty, [.. cimzettek], adat.ToString()));
                                }

                                await iro.WriteLineAsync("250 OK");
                                break;
                            case "QUIT":
                                await iro.WriteLineAsync("221 Bye");
                                return;
                            default:
                                await iro.WriteLineAsync("250 OK");
                                break;
                        }
                    }
                }
            }
            catch (Exception ex) when (ex is OperationCanceledException or IOException or ObjectDisposedException)
            {
                // A kliens bontott, vagy a szerver leáll.
            }
        }
    }
}

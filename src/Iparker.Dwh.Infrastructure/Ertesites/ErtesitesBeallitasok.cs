using System.Net.Mail;
using Iparker.Dwh.Core.Ertesites;

namespace Iparker.Dwh.Infrastructure.Ertesites;

/// <summary>
/// Az értesítő beállításai (SPEC 7.4, 10: <c>Ertesites:Smtp:Host</c> / <c>Port</c> / <c>Felado</c>,
/// <c>Ertesites:Cimzettek:Uzemelteto</c> / <c>Szakrendszergazda</c>). Belső relay, hitelesítés nélkül. A konfigurációból
/// kötés és a <c>ValidateOnStart</c> a Worker dolga (T-3.x).
/// </summary>
public sealed record ErtesitesBeallitasok
{
    /// <summary>Az alapértelmezett port (7.4).</summary>
    public const int AlapPort = 25;

    /// <summary>Létrehozza és ellenőrzi a beállításokat.</summary>
    /// <param name="host">A relay hostneve vagy IP-címe.</param>
    /// <param name="port">A relay portja (1–65535).</param>
    /// <param name="felado">A feladó címe.</param>
    /// <param name="uzemelteto">Az üzemeltetők címei (lehet üres).</param>
    /// <param name="szakrendszergazda">A szakrendszergazdák címei (lehet üres).</param>
    public ErtesitesBeallitasok(
        string host,
        int port,
        string felado,
        IReadOnlyCollection<string> uzemelteto,
        IReadOnlyCollection<string> szakrendszergazda)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(host);
        ArgumentOutOfRangeException.ThrowIfLessThan(port, 1);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(port, 65535);
        ArgumentNullException.ThrowIfNull(uzemelteto);
        ArgumentNullException.ThrowIfNull(szakrendszergazda);

        Host = host.Trim();
        Port = port;
        Felado = Cim(felado, nameof(felado));
        Uzemelteto = [.. uzemelteto.Select(c => Cim(c, nameof(uzemelteto)))];
        Szakrendszergazda = [.. szakrendszergazda.Select(c => Cim(c, nameof(szakrendszergazda)))];
    }

    /// <summary>A relay hostneve.</summary>
    public string Host { get; }

    /// <summary>A relay portja.</summary>
    public int Port { get; }

    /// <summary>A feladó címe.</summary>
    public string Felado { get; }

    /// <summary>Az üzemeltetők címei.</summary>
    public IReadOnlyList<string> Uzemelteto { get; }

    /// <summary>A szakrendszergazdák címei.</summary>
    public IReadOnlyList<string> Szakrendszergazda { get; }

    /// <summary>
    /// A konfiguráció <c>;</c>-vel elválasztott címlistája (SPEC 10): a szóközök levágva, az üres elemek kihagyva. A címek
    /// ellenőrzése a konstruktorban történik.
    /// </summary>
    public static IReadOnlyList<string> Cimlista(string? lista) =>
        string.IsNullOrWhiteSpace(lista)
            ? []
            : lista.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    /// <summary>A csoportok címei, ismétlés nélkül (kis- és nagybetűtől függetlenül), az első előfordulás sorrendjében.</summary>
    public IReadOnlyList<string> Cimek(IEnumerable<ErtesitesCimzett> csoportok)
    {
        ArgumentNullException.ThrowIfNull(csoportok);

        return
        [
            .. csoportok
                .SelectMany(cs => cs switch
                {
                    ErtesitesCimzett.Uzemelteto => Uzemelteto,
                    ErtesitesCimzett.Szakrendszergazda => Szakrendszergazda,
                    _ => throw new ArgumentOutOfRangeException(nameof(csoportok), cs, "Ismeretlen címzettcsoport."),
                })
                .Distinct(StringComparer.OrdinalIgnoreCase),
        ];
    }

    private static string Cim(string? cim, string parameterNev)
    {
        if (string.IsNullOrWhiteSpace(cim) || !MailAddress.TryCreate(cim.Trim(), out var cimObjektum)
            || !string.Equals(cimObjektum.Address, cim.Trim(), StringComparison.Ordinal))
        {
            // A cím nem kerül az üzenetbe: a hibaüzenet naplóba juthat.
            throw new ArgumentException("Érvénytelen e-mail-cím a beállításokban.", parameterNev);
        }

        return cimObjektum.Address;
    }
}

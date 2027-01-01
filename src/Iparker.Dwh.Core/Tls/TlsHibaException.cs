using Iparker.Dwh.Core.Hibakezeles;

namespace Iparker.Dwh.Core.Tls;

/// <summary>
/// A gateway tanúsítványa nem fogadható el (BR-65e). Az üzenet megnevezi az okot (pl. „ismeretlen gyökér: …”). Nem
/// átmeneti hiba: nincs újrapróbálás, a küldés 60 lesz, és azonnali értesítés megy.
/// </summary>
public sealed class TlsHibaException : Exception
{
    public TlsHibaException()
    {
    }

    public TlsHibaException(string message)
        : base(message)
    {
    }

    public TlsHibaException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Létrehozza a kivételt az okkal.</summary>
    /// <param name="oka">Az elutasítás oka.</param>
    /// <param name="message">Az okot megnevező üzenet.</param>
    /// <param name="innerException">A kiváltó kivétel (pl. <c>AuthenticationException</c>).</param>
    public TlsHibaException(TlsHibaOka oka, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Oka = oka;
    }

    /// <summary>A hiba jellege a BR-60 szerinti osztályozáshoz: hitelesítési hiba, nem átmeneti.</summary>
    public static HibaJelleg Jelleg => HibaJelleg.Hitelesites;

    /// <summary>Az elutasítás oka.</summary>
    public TlsHibaOka? Oka { get; }
}

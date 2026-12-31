using Iparker.Dwh.Core.Tls;

namespace Iparker.Dwh.Infrastructure.Tls;

/// <summary>A gateway tanúsítványának ellenőrzési eredménye (BR-65).</summary>
public abstract record TlsEllenorzes
{
    private TlsEllenorzes()
    {
    }

    /// <summary>Elfogadott tanúsítvány; az adatai a BR-65d szerint rögzítendők.</summary>
    /// <param name="Info">A tanúsítvány adatai.</param>
    public sealed record Ervenyes(TanusitvanyInfo Info) : TlsEllenorzes;

    /// <summary>Elutasított tanúsítvány, az okot megnevező üzenettel (BR-65e).</summary>
    /// <param name="Oka">Az ok.</param>
    /// <param name="Uzenet">Az üzenet.</param>
    public sealed record Hibas(TlsHibaOka Oka, string Uzenet) : TlsEllenorzes
    {
        /// <summary>A hívó (pl. SOAP kliens) által dobandó kivétel.</summary>
        /// <param name="innerException">A kiváltó kivétel (pl. <c>AuthenticationException</c>).</param>
        public TlsHibaException Kivetel(Exception? innerException = null) => new(Oka, Uzenet, innerException);
    }
}

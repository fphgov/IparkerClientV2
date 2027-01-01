using Iparker.Dwh.Core.Szivveres;

namespace Iparker.Dwh.Worker.Szivveres;

/// <summary>
/// Az utolsó sikeres szívverés időpontja a folyamaton belül: a szívverés írja, a <c>/health</c> olvassa (SPEC 9.4/7).
/// </summary>
internal sealed class SzivveresFigyelo(TimeProvider ido)
{
    // Az UtcTicks; 0, amíg nem volt sikeres szívverés. Az Interlocked miatt szálbiztos.
    private long _utolsoSikeres;

    /// <summary>Az utolsó sikeres szívverés; <c>null</c>, ha még nem volt.</summary>
    public DateTimeOffset? UtolsoSikeres => Interlocked.Read(ref _utolsoSikeres) is var t and > 0 ? new DateTimeOffset(t, TimeSpan.Zero) : null;

    /// <summary>Igaz, ha a worker egészséges (<see cref="SzivveresSzabaly.Egeszseges"/>).</summary>
    public bool Egeszseges => SzivveresSzabaly.Egeszseges(UtolsoSikeres, ido.GetUtcNow());

    /// <summary>Rögzíti a sikeres szívverést.</summary>
    public void Sikeres(DateTimeOffset idopont) => Interlocked.Exchange(ref _utolsoSikeres, idopont.UtcTicks);
}

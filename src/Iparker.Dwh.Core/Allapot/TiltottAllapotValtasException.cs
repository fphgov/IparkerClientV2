namespace Iparker.Dwh.Core.Allapot;

/// <summary>
/// Az állapotváltás nem szerepel a megengedett átmenetek között (BR-53). Programhiba vagy váratlan adat: a váltás nem
/// történik meg.
/// </summary>
public sealed class TiltottAllapotValtasException : InvalidOperationException
{
    public TiltottAllapotValtasException()
    {
    }

    public TiltottAllapotValtasException(string message)
        : base(message)
    {
    }

    public TiltottAllapotValtasException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public TiltottAllapotValtasException(int? regiStatusz, int ujStatusz, ValtasForrasa forras)
        : base($"Tiltott állapotváltás (BR-53): {regiStatusz?.ToString(System.Globalization.CultureInfo.InvariantCulture) ?? "∅"} → {ujStatusz.ToString(System.Globalization.CultureInfo.InvariantCulture)}, forrás: {forras}.")
    {
        RegiStatusz = regiStatusz;
        UjStatusz = ujStatusz;
        Forras = forras;
    }

    /// <summary>Az előző állapot.</summary>
    public int? RegiStatusz { get; }

    /// <summary>A kért új állapot.</summary>
    public int? UjStatusz { get; }

    /// <summary>A váltás forrása.</summary>
    public ValtasForrasa? Forras { get; }
}

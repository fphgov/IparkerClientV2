namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// A feltöltés újrapróbálásának beállításai (BR-61, BR-61a; SPEC 10: <c>Dwh:Feltoltes:MaxProbalkozas</c>,
/// <c>Dwh:FeltoltesIdokorlatMp</c>). A várakozás rögzített: 2, 4, 8, 16 … mp, legfeljebb 300 mp.
/// </summary>
public sealed record FeltoltesUjraprobalas
{
    /// <summary>A várakozás felső korlátja (BR-61).</summary>
    public static readonly TimeSpan MaxVarakozas = TimeSpan.FromSeconds(300);

    /// <summary>Létrehozza a beállításokat.</summary>
    /// <param name="maxProbalkozas">A kísérletek legnagyobb száma, legalább 1.</param>
    /// <param name="idokorlat">Egy kísérlet időkorlátja, pozitív.</param>
    public FeltoltesUjraprobalas(int maxProbalkozas, TimeSpan idokorlat)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(maxProbalkozas, 1);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(idokorlat, TimeSpan.Zero);
        MaxProbalkozas = maxProbalkozas;
        Idokorlat = idokorlat;
    }

    /// <summary>A kísérletek legnagyobb száma.</summary>
    public int MaxProbalkozas { get; }

    /// <summary>Egy kísérlet időkorlátja.</summary>
    public TimeSpan Idokorlat { get; }

    /// <summary>A várakozás a <paramref name="sikertelenKiserlet"/>-edik sikertelen kísérlet után: min(2^n, 300) mp.</summary>
    /// <param name="sikertelenKiserlet">Az eddigi kísérletek száma, legalább 1.</param>
    public static TimeSpan Varakozas(int sikertelenKiserlet)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(sikertelenKiserlet, 1);

        // 2^9 = 512 > 300: innen a korlát, a hatványozás túlcsordulása nélkül.
        return sikertelenKiserlet >= 9 ? MaxVarakozas : TimeSpan.FromSeconds(Math.Min(1 << sikertelenKiserlet, MaxVarakozas.TotalSeconds));
    }
}

namespace Iparker.Dwh.Core.Eloellenorzes;

/// <summary>Az előellenőrzés eredménye (FR-07). Ha van hiba, a csomag nem mehet el.</summary>
/// <param name="Hibak">A hibák, állományonként a felfedezés sorrendjében.</param>
public sealed record EloellenorzesEredmeny(IReadOnlyList<EloellenorzesHiba> Hibak)
{
    public bool Rendben => Hibak.Count == 0;
}

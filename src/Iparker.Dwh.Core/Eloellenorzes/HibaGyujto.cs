namespace Iparker.Dwh.Core.Eloellenorzes;

/// <summary>A hibák gyűjtése (kód, állomány, oszlop) szerint összesítve, a felfedezés sorrendjében.</summary>
internal sealed class HibaGyujto
{
    private readonly List<Bejegyzes> _bejegyzesek = [];
    private readonly Dictionary<(int Kod, string Allomany, string? Oszlop), Bejegyzes> _index = [];

    /// <summary>Nem sorhoz kötött hiba (név, hiányzó állomány, kódolás).</summary>
    public void Allomany(int kod, string allomany) => Bejegyzesnek(kod, allomany, null).Darab++;

    /// <summary>Egy sor hibája; a sorszám 1-től számít, 1 a fejléc.</summary>
    public void Sor(int kod, string allomany, string? oszlop, int sorszam)
    {
        var bejegyzes = Bejegyzesnek(kod, allomany, oszlop);
        bejegyzes.Darab++;
        if (bejegyzes.Sorok.Count < CsomagEloellenorzes.MaxSorszam)
        {
            bejegyzes.Sorok.Add(sorszam);
        }
    }

    public EloellenorzesEredmeny Eredmeny() => new(
        [.. _bejegyzesek.Select(b => new EloellenorzesHiba(b.Kod, b.Allomany, b.Oszlop, b.Darab, [.. b.Sorok]))]);

    private Bejegyzes Bejegyzesnek(int kod, string allomany, string? oszlop)
    {
        if (!_index.TryGetValue((kod, allomany, oszlop), out var bejegyzes))
        {
            bejegyzes = new Bejegyzes(kod, allomany, oszlop);
            _index.Add((kod, allomany, oszlop), bejegyzes);
            _bejegyzesek.Add(bejegyzes);
        }

        return bejegyzes;
    }

    private sealed record Bejegyzes(int Kod, string Allomany, string? Oszlop)
    {
        public int Darab { get; set; }

        public List<int> Sorok { get; } = [];
    }
}

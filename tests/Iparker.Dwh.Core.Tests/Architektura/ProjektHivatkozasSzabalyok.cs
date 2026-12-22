namespace Iparker.Dwh.Core.Tests.Architektura;

/// <summary>
/// A projektek között megengedett hivatkozások (SPEC 9.2): a Core IO-mentes, és nem függ az Infrastructure-től
/// és a Workertől; az Infrastructure nem függ a Workertől.
/// </summary>
internal static class ProjektHivatkozasSzabalyok
{
    private static readonly Dictionary<string, string[]> _megengedett = new(StringComparer.Ordinal)
    {
        ["Iparker.Dwh.Core"] = [],
        ["Iparker.Dwh.Infrastructure"] = ["Iparker.Dwh.Core"],
        ["Iparker.Dwh.Worker"] = ["Iparker.Dwh.Core", "Iparker.Dwh.Infrastructure"],
    };

    public static IReadOnlyList<string> Ellenoriz(IEnumerable<ProjektInfo> projektek)
    {
        var hibak = new List<string>();

        foreach (var projekt in projektek)
        {
            if (!_megengedett.TryGetValue(projekt.Nev, out var megengedett))
            {
                hibak.Add($"{projekt.Nev}: ismeretlen projekt; vedd fel a {nameof(ProjektHivatkozasSzabalyok)} táblájába.");
                continue;
            }

            foreach (var hivatkozas in projekt.Hivatkozasok)
            {
                if (!megengedett.Contains(hivatkozas, StringComparer.Ordinal))
                {
                    hibak.Add($"{projekt.Nev} → {hivatkozas}: nem megengedett hivatkozás (SPEC 9.2).");
                }
            }
        }

        return hibak;
    }
}

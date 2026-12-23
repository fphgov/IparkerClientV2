using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Formazas;

/// <summary>Egy DB-ből olvasott sor értékeinek elérése (kulcs: a DB-oszlopnév).</summary>
internal static class NyersSor
{
    /// <summary>Az oszlop nyers értéke; hiányzó oszlop programhiba (a leválogatás és a leíró eltér).</summary>
    public static object? Ertek(AllomanyLeiro leiro, IReadOnlyDictionary<string, object?> sor, string oszlop)
    {
        ArgumentNullException.ThrowIfNull(sor);
        return sor.TryGetValue(oszlop, out var ertek)
            ? ertek
            : throw new MezoFormazasException($"{leiro.Nev}: a sorban nincs '{oszlop}' oszlop.");
    }
}

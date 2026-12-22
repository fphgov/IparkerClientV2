namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>Szándékos, dokumentált eltérés a spectől (15.2); az <see cref="Indoklas"/> szabályazonosítóval.</summary>
internal sealed record SpecKivetel(string Adatkor, string Allomany, string? Oszlop, ElteresFajta Fajta, string Indoklas)
{
    public bool Fedi(SpecElteres elteres) =>
        elteres.Adatkor == Adatkor
        && elteres.Allomany == Allomany
        && elteres.Oszlop == Oszlop
        && elteres.Fajta == Fajta;
}

namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>Egy állomány az üzleti melléklet „Állományok” fülén, az oszlopaival sorrendben.</summary>
internal sealed record SpecAllomany(string Adatkor, string Nev, IReadOnlyList<SpecOszlop> Oszlopok);

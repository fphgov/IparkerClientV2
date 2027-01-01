namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>Egy oszlop az üzleti melléklet „Állományok” fülén.</summary>
internal sealed record SpecOszlop(string Nev, string Adattipus, string? Formatum, bool ElsodlegesKulcs, string? Deperszon);

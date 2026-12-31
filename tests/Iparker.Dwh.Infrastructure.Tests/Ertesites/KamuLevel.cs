namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>Egy fogadott levél.</summary>
internal sealed record KamuLevel(string Felado, IReadOnlyList<string> Cimzettek, string Adat);

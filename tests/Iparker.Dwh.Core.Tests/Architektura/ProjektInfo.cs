namespace Iparker.Dwh.Core.Tests.Architektura;

/// <summary>Egy projekt neve és a projekt-hivatkozásainak neve (kiterjesztés nélkül).</summary>
internal sealed record ProjektInfo(string Nev, IReadOnlyList<string> Hivatkozasok);

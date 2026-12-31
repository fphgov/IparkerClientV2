using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>Egy naplóbejegyzés: szint, eseményazonosító, a kész üzenet és a kivétel.</summary>
internal sealed record NaploBejegyzes(LogLevel Szint, EventId Esemeny, string Uzenet, Exception? Kivetel);

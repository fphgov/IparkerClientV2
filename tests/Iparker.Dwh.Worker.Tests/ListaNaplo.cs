using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>A naplóbejegyzések gyűjtője a tesztekhez (szint, eseményazonosító, formázott üzenet).</summary>
internal sealed class ListaNaplo : ILoggerProvider, ILogger
{
    private readonly ConcurrentQueue<(LogLevel Szint, int Esemeny, string Uzenet)> _bejegyzesek = new();

    public IReadOnlyList<(LogLevel Szint, int Esemeny, string Uzenet)> Bejegyzesek => [.. _bejegyzesek];

    public ILogger CreateLogger(string categoryName) => this;

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        _bejegyzesek.Enqueue((logLevel, eventId.Id, formatter(state, exception)));
    }

    public void Dispose()
    {
    }
}

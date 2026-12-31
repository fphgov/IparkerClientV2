using Microsoft.Extensions.Logging;

namespace Iparker.Dwh.Infrastructure.Tests.Ertesites;

/// <summary>A naplóbejegyzéseket listába gyűjtő logger a tesztekhez.</summary>
internal sealed class ListaLogger<T> : ILogger<T>
{
    private readonly List<NaploBejegyzes> _bejegyzesek = [];

    public IReadOnlyList<NaploBejegyzes> Bejegyzesek
    {
        get
        {
            lock (_bejegyzesek)
            {
                return [.. _bejegyzesek];
            }
        }
    }

    public IDisposable? BeginScope<TState>(TState state)
        where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) => true;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        ArgumentNullException.ThrowIfNull(formatter);
        lock (_bejegyzesek)
        {
            _bejegyzesek.Add(new NaploBejegyzes(logLevel, eventId, formatter(state, exception), exception));
        }
    }
}

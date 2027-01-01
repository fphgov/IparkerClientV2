using System.Threading.Channels;
using Microsoft.Extensions.Time.Testing;

namespace Iparker.Dwh.Worker.Tests;

/// <summary>
/// A <see cref="FakeTimeProvider"/> köré: jelzi, ha a háttérszolgáltatás időzítőt indít (<c>Task.Delay</c>), így a teszt
/// tudja, mikor várakozik. A helyi időzónája szándékosan UTC (NFR-20).
/// </summary>
internal sealed class JelzoIdo(FakeTimeProvider fake) : TimeProvider
{
    private static readonly TimeSpan _varakozasKorlat = TimeSpan.FromSeconds(10);

    private readonly Channel<TimeSpan> _idozitok = Channel.CreateUnbounded<TimeSpan>();

    public FakeTimeProvider Fake { get; } = fake;

    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override long TimestampFrequency => Fake.TimestampFrequency;

    public override DateTimeOffset GetUtcNow() => Fake.GetUtcNow();

    public override long GetTimestamp() => Fake.GetTimestamp();

    public override ITimer CreateTimer(TimerCallback callback, object? state, TimeSpan dueTime, TimeSpan period)
    {
        var idozito = Fake.CreateTimer(callback, state, dueTime, period);
        _idozitok.Writer.TryWrite(dueTime);
        return idozito;
    }

    /// <summary>A következő elindított várakozás hossza.</summary>
    public async Task<TimeSpan> KovetkezoIdozitoAsync()
    {
        using var korlat = CancellationTokenSource.CreateLinkedTokenSource(TestContext.Current.CancellationToken);
        korlat.CancelAfter(_varakozasKorlat);
        return await _idozitok.Reader.ReadAsync(korlat.Token);
    }
}

namespace Iparker.Dwh.Infrastructure.Tests;

/// <summary>
/// Rögzített időt adó <see cref="TimeProvider"/> (NFR-20). A helyi időzónája szándékosan UTC, hogy a teszt kimutassa,
/// ha a kód a gép helyi időzónájával számolna.
/// </summary>
internal sealed class RogzitettIdo(DateTimeOffset most) : TimeProvider
{
    public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;

    public override DateTimeOffset GetUtcNow() => most.ToUniversalTime();
}

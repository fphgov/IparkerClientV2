namespace Iparker.Dwh.Infrastructure.Migracio;

/// <summary>A sémamigráció egy scriptnél hibával leállt (D-13); az addig lefutott scriptek érvényesek maradnak.</summary>
public sealed class SemaMigracioException : InvalidOperationException
{
    public SemaMigracioException()
    {
    }

    public SemaMigracioException(string message)
        : base(message)
    {
    }

    public SemaMigracioException(string message, Exception? innerException)
        : base(message, innerException)
    {
    }

    /// <summary>A hibás script neve, ha ismert.</summary>
    public string? Script { get; private init; }

    /// <summary>A kivétel a hibás script nevével.</summary>
    public static SemaMigracioException Scriptnel(string? script, Exception? innerException) =>
        new($"A sémamigráció a(z) {script ?? "?"} scriptnél hibával leállt.", innerException) { Script = script };
}

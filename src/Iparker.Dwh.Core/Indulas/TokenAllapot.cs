namespace Iparker.Dwh.Core.Indulas;

/// <summary>A gateway token állapota (FR-43).</summary>
public enum TokenAllapot
{
    /// <summary>Érvényes, a figyelmeztetési küszöbön kívül.</summary>
    Ervenyes,

    /// <summary>Érvényes, de a figyelmeztetési küszöbön belül lejár.</summary>
    HamarosanLejar,

    /// <summary>Lejárt: a gateway-hívások hitelesítési hibával buknak.</summary>
    Lejart,
}

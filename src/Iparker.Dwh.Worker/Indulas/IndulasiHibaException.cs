namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// Sikertelen indulási ellenőrzés (SPEC 9.4/5): a worker nem indul el. Az üzenet titkot (token, kapcsolati karakterlánc)
/// nem tartalmaz (NFR-10).
/// </summary>
public sealed class IndulasiHibaException : Exception
{
    public IndulasiHibaException()
    {
    }

    public IndulasiHibaException(string message)
        : base(message)
    {
    }

    public IndulasiHibaException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Létrehozza a kivételt az ellenőrzés nevével.</summary>
    /// <param name="ellenorzes">Az ellenőrzés neve (pl. <c>Sémaverzió</c>).</param>
    /// <param name="message">Az ok és a teendő.</param>
    /// <param name="innerException">A kiváltó kivétel, ha van.</param>
    public IndulasiHibaException(string ellenorzes, string message, Exception? innerException)
        : base(message, innerException) => Ellenorzes = ellenorzes;

    /// <summary>Az ellenőrzés neve.</summary>
    public string Ellenorzes { get; } = string.Empty;
}

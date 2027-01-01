namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Az állapotváltás nem írható: a küldés nem létezik, vagy az állapota közben már nem az, amelyből a váltás indult
/// (BR-52, BR-70). Ilyenkor sem a <c>KuldesLog</c>, sem a <c>KuldesLogEsemeny</c> nem változik.
/// </summary>
public sealed class AllapotUtkozesException : InvalidOperationException
{
    public AllapotUtkozesException()
    {
    }

    public AllapotUtkozesException(string message)
        : base(message)
    {
    }

    public AllapotUtkozesException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    /// <summary>Létrehozza a kivételt a küldés és a várt régi állapot megnevezésével.</summary>
    public AllapotUtkozesException(int kuldesLogId, int vartRegiStatusz)
        : base($"A {kuldesLogId} küldés nem létezik, vagy az állapota már nem {vartRegiStatusz}; az állapotváltás nem íródott ki.")
    {
        KuldesLogId = kuldesLogId;
        VartRegiStatusz = vartRegiStatusz;
    }

    /// <summary>A küldés.</summary>
    public int? KuldesLogId { get; }

    /// <summary>Az állapot, amelyből a váltás indult volna.</summary>
    public int? VartRegiStatusz { get; }
}

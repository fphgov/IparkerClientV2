namespace Iparker.Dwh.Core.Formazas;

/// <summary>
/// A nyers DB-érték CLR-típusa nem illik az oszlop <see cref="Adatkorok.DwhTipus"/>-ához. Programhiba:
/// a leíró vagy a séma nem egyezik (BR-01, BR-08); a csomag nem készülhet el.
/// </summary>
public sealed class MezoFormazasException : InvalidOperationException
{
    public MezoFormazasException()
    {
    }

    public MezoFormazasException(string message)
        : base(message)
    {
    }

    public MezoFormazasException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>
/// Csak az a sor kell, amelyben az oszlop értéke pozitív (NULL nem). A régi kliens
/// <c>uzletkertevjell</c>-nél a <c>VlatoTipusId &gt; 0</c> sorokat küldi.
/// </summary>
public sealed record PozitivFeltetel(string Oszlop) : SorFeltetel;

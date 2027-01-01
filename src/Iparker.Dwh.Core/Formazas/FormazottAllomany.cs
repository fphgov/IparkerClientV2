namespace Iparker.Dwh.Core.Formazas;

/// <summary>Egy <c>.dat</c> állomány szöveges tartalma (BR-07).</summary>
/// <param name="Tartalom">Fejléc és sorok <c>\n</c>-nel elválasztva, záró sorvég nélkül.</param>
/// <param name="SorDb">A fejléc nélküli sorok száma (a napló <c>sor_db</c> mezője, BR-09).</param>
public sealed record FormazottAllomany(string Tartalom, int SorDb);

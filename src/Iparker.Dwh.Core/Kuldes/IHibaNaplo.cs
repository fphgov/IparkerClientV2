namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// Az <c>ERRORS</c> hibanapló írása a régi formátumban (BR-64, SPEC 8.1). A strukturált naplóba írás a hívó dolga.
/// </summary>
public interface IHibaNaplo
{
    /// <summary>Egy bejegyzés rögzítése; az <c>ERRORDATE</c> a helyi idő (SPEC 8, 0.14).</summary>
    Task RogzitAsync(HibaBejegyzes bejegyzes, CancellationToken cancellationToken);
}

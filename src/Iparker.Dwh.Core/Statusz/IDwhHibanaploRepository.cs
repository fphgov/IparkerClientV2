namespace Iparker.Dwh.Core.Statusz;

/// <summary>A DWH hibanaplóinak tára (<c>DwhHibanaplo</c>, SPEC 8.2, FR-04): a nyers napló mindig eltárolódik (BR-63).</summary>
public interface IDwhHibanaploRepository
{
    /// <summary>Elmenti a hibanaplót; a <c>Letoltve</c> a helyi idő (SPEC 8, 0.14).</summary>
    /// <param name="kuldesLogId">A küldés.</param>
    /// <param name="fajlnev">A DWH által adott fájlnév.</param>
    /// <param name="tartalom">A napló szövege.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task MentAsync(int kuldesLogId, string fajlnev, string tartalom, CancellationToken cancellationToken);
}

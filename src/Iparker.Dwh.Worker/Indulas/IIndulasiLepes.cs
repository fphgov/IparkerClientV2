namespace Iparker.Dwh.Worker.Indulas;

/// <summary>
/// Egy indulási ellenőrzés (SPEC 9.4/5). A lépések a regisztráció sorrendjében futnak; ha egy lépés
/// <see cref="IndulasiHibaException"/>-t dob, a worker nem indul el.
/// </summary>
public interface IIndulasiLepes
{
    /// <summary>Lefuttatja az ellenőrzést.</summary>
    /// <exception cref="IndulasiHibaException">Az ellenőrzés sikertelen, a worker nem indulhat.</exception>
    Task VegrehajtAsync(CancellationToken cancellationToken);
}

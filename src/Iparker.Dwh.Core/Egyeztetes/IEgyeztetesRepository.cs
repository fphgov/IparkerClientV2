namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Az automatikus egyeztetés (6.9a) adatbázis-műveletei. A <c>KuldesLog</c> repója valósítja meg: az állapotot az is
/// csak az állapotgép által jóváhagyott váltással és eseménnyel írja (BR-52, BR-53).
/// </summary>
public interface IEgyeztetesRepository
{
    /// <summary>
    /// Az adatkör összes küldése az egyeztetéshez, azonosító szerint növekvő sorrendben. Hiányzó <c>IdoszakVege</c>
    /// esetén az időszak vége az eleje (régi rekord, R-08); a <c>'null'</c> szöveges checksum hiányzó érték (SPEC 8.1).
    /// </summary>
    /// <param name="adatkorId">Az adatkör.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task<IReadOnlyList<KuldesAllapot>> EgyeztetesKuldesekAsync(int adatkorId, CancellationToken cancellationToken);

    /// <summary>
    /// Az adatkörben a megadott üzleti napon (Europe/Budapest) lefutott, javítást végző automatikus egyeztetések száma
    /// (BR-59b): az egyeztetés forrású, 50-re váltó események száma. Javításonként pontosan egy ilyen esemény van; a
    /// csomagnév szerinti egyeztetés (BR-58/1: 3 vagy 902) és a lánc-igazítás nem számít bele.
    /// </summary>
    /// <param name="adatkorId">Az adatkör.</param>
    /// <param name="nap">Az üzleti nap.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task<int> MaiEgyeztetesekSzamaAsync(int adatkorId, DateOnly nap, CancellationToken cancellationToken);

    /// <summary>
    /// Végrehajtja a javítást: minden állapotváltás és eseménye, valamint az igazolt küldés <c>UzenetAzonosito</c>-ja egy
    /// tranzakcióban (BR-52, BR-59). Ha bármelyik küldés állapota közben megváltozott, semmi nem íródik ki.
    /// </summary>
    /// <param name="javitas">Az <see cref="EgyeztetesSzabaly.Dont"/> eredménye.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <exception cref="Allapot.TiltottAllapotValtasException">Egy váltás nem megengedett (BR-53).</exception>
    /// <exception cref="Kuldes.AllapotUtkozesException">Egy küldés nem létezik, vagy az állapota közben megváltozott.</exception>
    Task EgyeztetestVegrehajtAsync(EgyeztetesDontes.Javitas javitas, CancellationToken cancellationToken);
}

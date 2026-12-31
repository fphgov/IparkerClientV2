using Iparker.Dwh.Core.Adatkorok;

namespace Iparker.Dwh.Core.Deperszonalizalas;

/// <summary>
/// A központi Deperson szolgáltatás (SPEC 7.2, BR-50 – BR-53d). Egy hívás egy állományt deperszonalizál; újrapróbálás
/// nincs benne (a BR-60 szerinti újrapróbálás és a BR-50 szerinti „kell-e hívni” a hívó dolga).
/// </summary>
public interface IDeperson
{
    /// <summary>
    /// Deperszonalizálja az állomány teljes szövegét (fejléc + sorok, BR-51d), és ellenőrzi a választ (BR-53d).
    /// </summary>
    /// <param name="allomany">A deperszonalizálandó állomány leírója (<see cref="AllomanyLeiro.Deperszonalizalando"/>).</param>
    /// <param name="tartalom">Az állomány teljes szövege (BR-07: <c>\n</c> sorvég, záró sorvég nélkül).</param>
    /// <param name="csomagMappa">A csomagmappa neve (a régi kliens <c>fileName</c> paramétere).</param>
    /// <param name="futasNapja">A futás napja (Europe/Budapest), a <c>dataSourceCode</c>-hoz.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <returns>A deperszonalizált teljes állomány, ugyanazzal a fejléccel és sorszámmal.</returns>
    /// <exception cref="DepersonHibaException">A Deperson hibát adott, vagy a válasz nem felel meg (BR-53d).</exception>
    Task<string> DeperszonalizalAsync(
        AllomanyLeiro allomany,
        string tartalom,
        string csomagMappa,
        DateOnly futasNapja,
        CancellationToken cancellationToken);
}

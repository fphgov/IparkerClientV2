using Iparker.Dwh.Core.Adatkorok;
using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Levalogatas;

/// <summary>
/// Egy állomány sorainak leválogatása a forrásból (BR-10a – BR-10c). A megvalósítás az Infrastructure-ben van; a SQL
/// a leíróból készül (BR-01, D-10).
/// </summary>
public interface ILevalogato
{
    /// <summary>
    /// Az időszakban módosult rekordok, teljes rekordként (BR-10c). A sor kulcsa a DB-oszlopnév
    /// (<see cref="AllomanyLeiro.ForrasOszlopok"/>), a NULL érték <see langword="null"/>. A sorrend nem meghatározott;
    /// a rendezés a <see cref="Formazas.SorRendezo"/> dolga (BR-08a).
    /// </summary>
    /// <param name="allomany">Az állomány leírója.</param>
    /// <param name="idoszak">A küldési időszak (BR-10).</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> LevalogatAsync(
        AllomanyLeiro allomany,
        KuldesiIdoszak idoszak,
        CancellationToken cancellationToken);
}

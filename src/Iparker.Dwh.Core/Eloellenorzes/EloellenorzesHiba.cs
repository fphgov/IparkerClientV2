using System.Globalization;

namespace Iparker.Dwh.Core.Eloellenorzes;

/// <summary>
/// Az előellenőrzés egy hibája (FR-07): egy DWH-hibakód egy állományban, oszlop szerint összesítve. Mezőértéket
/// szándékosan nem tartalmaz, mert az személyes adat lehet (NFR-30); csak helyet és darabszámot.
/// </summary>
/// <param name="Hibakod">A DWH-hibakód (<see cref="DwhHibakod"/>).</param>
/// <param name="Allomany">Az állomány vagy a csomag neve.</param>
/// <param name="Oszlop">Az érintett oszlop, ha értelmezett.</param>
/// <param name="HibasSorokSzama">Hány sorban fordult elő (állományszintű hibánál 1).</param>
/// <param name="ElsoSorok">
/// Az első legfeljebb <see cref="CsomagEloellenorzes.MaxSorszam"/> hibás sor sorszáma; 1 a fejléc (a napló első
/// sora). Üres, ha a hiba nem sorhoz kötött.
/// </param>
public sealed record EloellenorzesHiba(
    int Hibakod,
    string Allomany,
    string? Oszlop,
    int HibasSorokSzama,
    IReadOnlyList<int> ElsoSorok)
{
    /// <summary>A naplóba és a <c>KuldesLog</c> hibaüzenetébe írható szöveg, mezőérték nélkül.</summary>
    public string Uzenet()
    {
        var oszlop = Oszlop is null ? string.Empty : $", oszlop: {Oszlop}";
        var sorok = ElsoSorok.Count == 0
            ? string.Empty
            : $", {HibasSorokSzama} esetben, sor: {string.Join(", ", ElsoSorok.Select(s => s.ToString(CultureInfo.InvariantCulture)))}";
        return string.Create(
            CultureInfo.InvariantCulture,
            $"DWH {Hibakod} ({DwhHibakod.Leiras(Hibakod)}): {Allomany}{oszlop}{sorok}");
    }
}

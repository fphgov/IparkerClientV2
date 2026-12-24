using Iparker.Dwh.Core.Allapot;

namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Az egyeztetés (BR-59) vagy a lánc-igazítás előnézetének (BR-59d) eredménye. Semmit nem módosít: a végrehajtás a
/// hívó dolga, a váltásokat és az <c>UzenetAzonosito</c>-t egy tranzakcióban írja.
/// </summary>
public abstract record EgyeztetesDontes
{
    private EgyeztetesDontes()
    {
    }

    /// <summary>
    /// A lánc javítható: a DWH által igazolt küldés 50 lesz, a rá épülő, elutasított küldések 902 (BR-59).
    /// </summary>
    /// <param name="Valtasok">Az állapotváltások, az állapotgépen ellenőrizve (BR-52, BR-53).</param>
    /// <param name="IgazoltKuldesLogId">A DWH által igazolt küldés.</param>
    /// <param name="UjUzenetAzonosito">
    /// Az igazolt küldés új <c>UzenetAzonosito</c>-ja; <see langword="null"/>, ha a meglévő marad.
    /// </param>
    /// <param name="ElozoChecksum">A folytatás előző checksumja: az igazolt küldésé (BR-59a).</param>
    /// <param name="KovetkezoTol">A következő küldés első napja: <c>B + 1</c> (BR-10, BR-59).</param>
    public sealed record Javitas(
        IReadOnlyList<AllapotValtas> Valtasok,
        int IgazoltKuldesLogId,
        string? UjUzenetAzonosito,
        string ElozoChecksum,
        DateOnly KovetkezoTol) : EgyeztetesDontes;

    /// <summary>
    /// A kliens utolsó sikeres küldése is <c>[A, B]</c>: a 203 más okból jött, automatikus javítás nincs, értesítés
    /// megy (BR-59).
    /// </summary>
    /// <param name="SikeresKuldesLogId">A kliens utolsó sikeres küldése.</param>
    public sealed record NincsTeendo(int SikeresKuldesLogId) : EgyeztetesDontes;

    /// <summary>
    /// Automatikus javítás nincs, a lánc blokkolt, admin döntés kell (BR-59, BR-59b, FR-15).
    /// </summary>
    /// <param name="Ok">A blokkolás oka.</param>
    public sealed record Blokkolt(BlokkolasOka Ok) : EgyeztetesDontes;
}

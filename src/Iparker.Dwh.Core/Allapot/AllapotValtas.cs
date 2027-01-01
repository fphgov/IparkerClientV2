namespace Iparker.Dwh.Core.Allapot;

/// <summary>
/// Egy megengedett állapotváltás: a <c>KuldesLog.FolyamatStatuszId</c> új értéke és a <c>KuldesLogEsemeny</c> sor
/// tartalma (BR-52, SPEC 8.2). A kettőt a repó egy tranzakcióban írja.
/// </summary>
/// <param name="KuldesLogId">A küldés.</param>
/// <param name="RegiStatusz">Az előző állapot; új küldésnél <see langword="null"/>.</param>
/// <param name="UjStatusz">Az új állapot.</param>
/// <param name="Idopont">A váltás ideje (<see cref="TimeProvider"/>-ből, NFR-20).</param>
/// <param name="Forras">A váltás forrása.</param>
/// <param name="Uzenet">Kiegészítő szöveg (pl. a DWH nyers státuszszövege, indoklás); személyes adat és titok nem.</param>
/// <param name="KuldesFeladatId">A váltást kiváltó feladat, ha van.</param>
public sealed record AllapotValtas(
    int KuldesLogId,
    int? RegiStatusz,
    int UjStatusz,
    DateTimeOffset Idopont,
    ValtasForrasa Forras,
    string? Uzenet,
    int? KuldesFeladatId)
{
    /// <summary>A <c>KuldesLogEsemeny.Uzenet</c> oszlop hossza (SPEC 8.2).</summary>
    public const int UzenetMaxHossz = 2000;

    /// <summary>
    /// A <c>KuldesLogEsemeny.Uzenet</c> értéke: <c>[forrás]</c>, utána szóközzel az üzenet, legfeljebb
    /// <see cref="UzenetMaxHossz"/> karakter.
    /// </summary>
    public string EsemenyUzenet
    {
        get
        {
            var szoveg = string.IsNullOrWhiteSpace(Uzenet) ? $"[{Forras}]" : $"[{Forras}] {Uzenet}";
            return szoveg.Length <= UzenetMaxHossz ? szoveg : szoveg[..UzenetMaxHossz];
        }
    }
}

using Iparker.Dwh.Core.Allapot;
using Iparker.Dwh.Core.Feladat;
using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// A <c>KuldesLog</c> és a <c>KuldesLogEsemeny</c> elérése (SPEC 8.1, 8.2). Az állapotot csak ez a repó írja, mindig a
/// <see cref="AllapotGep"/> által jóváhagyott váltással és eseménnyel, egy tranzakcióban (BR-52, BR-53).
/// </summary>
public interface IKuldesLogRepository
{
    /// <summary>A küldés, vagy <see langword="null"/>, ha nincs ilyen.</summary>
    Task<KuldesLog?> LekerAsync(int kuldesLogId, CancellationToken cancellationToken);

    /// <summary>
    /// Az adatkör utolsó sikeres (50 vagy 6, BR-54) küldése, a legnagyobb azonosító szerint; ez a BR-10 időszak-szabály
    /// bemenete. Sikeres küldés nélkül <see langword="null"/> (BR-13).
    /// </summary>
    Task<KuldesLog?> UtolsoSikeresAsync(int adatkorId, CancellationToken cancellationToken);

    /// <summary>
    /// A helyi folyamatban lévő (1 csomagelőkészítés, 2 küldés indítása) küldések, mindkét adatkörből, azonosító szerint
    /// növekvő sorrendben; a megszakadt küldések felismerésének bemenete (BR-55).
    /// </summary>
    Task<IReadOnlyList<KuldesLog>> HelyiFolyamatbanAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Az adatkör (<see langword="null"/> esetén mindkét adatkör) küldései a feladat-validációhoz (FR-19), azonosító
    /// szerint növekvő sorrendben. A <see cref="FeladatKuldes.FeltoltesKozbenMegszakadt"/> a 901-es küldésnél igaz, ha a
    /// 901-re váltás utolsó eseménye 2-es állapotból történt, vagy nincs ilyen esemény (régi 901, SPEC 0.11); hiányzó
    /// <c>IdoszakVege</c> esetén az időszak vége az eleje (régi rekord, R-08).
    /// </summary>
    Task<IReadOnlyList<FeladatKuldes>> FeladatKuldesekAsync(int? adatkorId, CancellationToken cancellationToken);

    /// <summary>
    /// Az azonos adatkörű és azonos <c>tol</c>–<c>ig</c> időszakú korábbi küldések <c>KuldesSorszama</c> értékei,
    /// <b>állapottól függetlenül</b> (BR-14, SPEC 0.7); a <see cref="Formazas.CsomagVerzio.Kovetkezo"/> bemenete.
    /// </summary>
    Task<IReadOnlyList<int>> KorabbiSorszamokAsync(int adatkorId, KuldesiIdoszak idoszak, CancellationToken cancellationToken);

    /// <summary>
    /// Új küldés 1-es állapottal (csomagelőkészítés), a <c>null → 1</c> eseménnyel együtt, egy tranzakcióban (BR-52).
    /// </summary>
    /// <returns>Az új <c>KuldesLog.Id</c>; mindig pozitív (R-17).</returns>
    Task<int> LetrehozAsync(UjKuldesLog kuldes, int? kuldesFeladatId, CancellationToken cancellationToken);

    /// <summary>
    /// Állapotváltás: a <c>KuldesLog</c> állapota (és a <paramref name="mezok"/>) és a <c>KuldesLogEsemeny</c> sor egy
    /// tranzakcióban (BR-52). A váltás csak akkor íródik ki, ha a küldés állapota még a <see cref="AllapotValtas.RegiStatusz"/>.
    /// </summary>
    /// <param name="valtas">Az <see cref="AllapotGep.Valt"/> eredménye; régi állapot nélkül nem lehet (az a létrehozás).</param>
    /// <param name="mezok">Az állapottal együtt írt mezők; <see langword="null"/>, ha csak az állapot változik.</param>
    /// <param name="cancellationToken">Megszakítás.</param>
    /// <exception cref="ArgumentException">A váltásnak nincs régi állapota.</exception>
    /// <exception cref="TiltottAllapotValtasException">A váltás nem megengedett (BR-53).</exception>
    /// <exception cref="AllapotUtkozesException">A küldés nem létezik, vagy az állapota közben megváltozott.</exception>
    Task AllapototValtAsync(AllapotValtas valtas, KuldesLogAdatok? mezok, CancellationToken cancellationToken);
}

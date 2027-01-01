using Iparker.Dwh.Core.Idoszak;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Az újravalidált, végrehajtható feladat.
/// </summary>
/// <param name="KuldesFeladatId">A feladat azonosítója (a <c>KuldesLogEsemeny.KuldesFeladatId</c>-hoz).</param>
/// <param name="Keres">A feladat kérése.</param>
/// <param name="Idoszak">A validáció szerinti időszak, ahol értelmezett (<see cref="FeladatValidacioEredmeny.Ervenyes"/>).</param>
public sealed record VegrehajtandoFeladat(int KuldesFeladatId, FeladatKeres Keres, KuldesiIdoszak? Idoszak);

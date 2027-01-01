using System.Text.Json.Serialization;
using Iparker.Dwh.Core.Egyeztetes;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A <c>Parameterek</c> JSON mezői (8.2). Mind opcionális; hogy a típushoz melyik kell, a <see cref="FeladatValidacio"/>
/// dönti el.
/// </summary>
/// <param name="KuldesLogId">Az érintett küldés.</param>
/// <param name="Tol">Az időszak eleje (<c>yyyy-MM-dd</c>).</param>
/// <param name="Ig">Az időszak vége (<c>yyyy-MM-dd</c>).</param>
/// <param name="DwhForras">A DWH szerinti időszak forrása (lánc-igazítás).</param>
/// <param name="ElonezetFeladatId">A jóváhagyott előnézet feladata (lánc-igazítás végrehajtása).</param>
public sealed record FeladatParameterErtekek(
    int? KuldesLogId = null,
    DateOnly? Tol = null,
    DateOnly? Ig = null,
    [property: JsonConverter(typeof(SzigoruEnumKonverter<IntervallumForrasa>))] IntervallumForrasa? DwhForras = null,
    int? ElonezetFeladatId = null)
{
    /// <summary>Paraméter nélkül.</summary>
    public static FeladatParameterErtekek Ures { get; } = new();
}

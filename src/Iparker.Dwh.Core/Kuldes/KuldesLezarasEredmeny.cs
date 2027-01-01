using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Kuldes;

/// <summary>A megszakadt küldés kézi lezárásának kimenete (FR-15).</summary>
public enum KuldesLezarasKimenet
{
    /// <summary>A küldés 901 → 902 váltott, eseménnyel.</summary>
    Lezarva,

    /// <summary>A küldés nincs meg.</summary>
    NincsKuldes,

    /// <summary>A küldés nem megszakadt (901), vagy az állapota a lezárás közben megváltozott (BR-53).</summary>
    NemZarhatoLe,
}

/// <summary>A megszakadt küldés kézi lezárásának eredménye (FR-15).</summary>
/// <param name="KuldesLogId">A küldés.</param>
/// <param name="Kimenet">A kimenet.</param>
/// <param name="Allapot">A küldés állapota a lezárás után (vagy a talált állapot); hiányzó küldésnél <see langword="null"/>.</param>
public sealed record KuldesLezarasEredmeny(int KuldesLogId, KuldesLezarasKimenet Kimenet, int? Allapot)
{
    /// <summary>A feladat lezárása: kész, ha a küldés 902 lett, egyébként hibás.</summary>
    public FeladatLezaras Lezaras() => Kimenet switch
    {
        KuldesLezarasKimenet.Lezarva => FeladatLezaras.Kesz($"A(z) {KuldesLogId} küldés kézzel lezárva: 901 → 902 (FR-15).", KuldesLogId),
        KuldesLezarasKimenet.NincsKuldes => FeladatLezaras.Hibas($"A(z) {KuldesLogId} küldés nem található (FR-15)."),
        _ => FeladatLezaras.Hibas($"A(z) {KuldesLogId} küldés nem zárható le: az állapota {Allapot}, csak megszakadt (901) küldés zárható le (FR-15).", KuldesLogId),
    };
}

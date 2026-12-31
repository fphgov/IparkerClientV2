namespace Iparker.Dwh.Core.Tls;

/// <summary>
/// A gateway elfogadott tanúsítványának adatai (BR-65d): ezek kerülnek a <c>WorkerAllapot</c>
/// <c>GatewayTanusitvanyLejarat</c> és <c>GatewayTanusitvanyInfo</c> mezőjébe.
/// </summary>
/// <param name="Alany">A levéltanúsítvány alanya.</param>
/// <param name="Kibocsato">A levéltanúsítvány kibocsátója.</param>
/// <param name="Gyoker">A lánc gyökerének alanya.</param>
/// <param name="Algoritmus">A levél kulcsának algoritmusa és mérete (pl. <c>RSA 3072</c>, <c>ECDSA 256</c>).</param>
/// <param name="ErvenyesTol">A levél érvényességének kezdete.</param>
/// <param name="Lejarat">A levél lejárata.</param>
public sealed record TanusitvanyInfo(
    string Alany,
    string Kibocsato,
    string Gyoker,
    string Algoritmus,
    DateTimeOffset ErvenyesTol,
    DateTimeOffset Lejarat)
{
    /// <summary>A <c>GatewayTanusitvanyInfo</c> oszlop hossza (SPEC 8.2).</summary>
    public const int InfoMaxHossz = 500;

    /// <summary>A <c>GatewayTanusitvanyInfo</c> szövege (alany, kibocsátó, gyökér, algoritmus), legfeljebb 500 karakter.</summary>
    public string Szoveg()
    {
        var szoveg = $"alany: {Alany}; kibocsátó: {Kibocsato}; gyökér: {Gyoker}; algoritmus: {Algoritmus}";
        return szoveg.Length <= InfoMaxHossz ? szoveg : szoveg[..InfoMaxHossz];
    }
}

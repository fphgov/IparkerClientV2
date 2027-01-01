namespace Iparker.Dwh.Core.Tls;

/// <summary>A gateway tanúsítványának elutasítási oka (BR-65e).</summary>
public enum TlsHibaOka
{
    /// <summary>A szerver nem küldött tanúsítványt.</summary>
    NincsTanusitvany,

    /// <summary>A lánc nem vezet a CA-könyvtár egyik gyökeréhez sem (ismeretlen gyökér vagy hiányzó köztes).</summary>
    IsmeretlenGyoker,

    /// <summary>A lánc egy eleme lejárt vagy még nem érvényes.</summary>
    Lejart,

    /// <summary>A tanúsítvány nem a hívott címre szól.</summary>
    NevElteres,

    /// <summary>Egyéb láncprobléma (pl. érvénytelen aláírás, nem szerver-hitelesítésre szól).</summary>
    EgyebLanc,
}

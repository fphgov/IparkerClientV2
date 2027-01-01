namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>Egy kapcsolatteszt-lépés kimenete.</summary>
/// <param name="Rendben">Elérhető-e a szolgáltatás.</param>
/// <param name="Uzenet">Rövid leírás; titok, kapcsolati karakterlánc és személyes adat nem lehet benne (NFR-10, NFR-30).</param>
public sealed record ProbaEredmeny(bool Rendben, string Uzenet)
{
    /// <summary>Elérhető.</summary>
    public static ProbaEredmeny Ok(string uzenet) => new(true, uzenet);

    /// <summary>Nem elérhető, vagy a lépés nem végezhető el.</summary>
    public static ProbaEredmeny Hiba(string uzenet) => new(false, uzenet);
}

namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>Egy kapcsolatteszt-lépés eredménye (a JSON <c>Lepesek</c> eleme, 0.27).</summary>
/// <param name="Nev">A lépés.</param>
/// <param name="Rendben">Elérhető-e.</param>
/// <param name="IdotartamMs">A lépés ideje ezredmásodpercben.</param>
/// <param name="Uzenet">Rövid leírás, titok és személyes adat nélkül.</param>
public sealed record LepesEredmeny(KapcsolattesztLepes Nev, bool Rendben, long IdotartamMs, string Uzenet);

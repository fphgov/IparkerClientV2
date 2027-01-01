namespace Iparker.Dwh.Core.Egyeztetes;

/// <summary>
/// Miért nem javítható a lánc automatikusan (BR-59, BR-59b, BR-59d).
/// </summary>
public enum BlokkolasOka
{
    /// <summary>Nincs <c>[A, B]</c> időszakú, javítható küldés a kliens utolsó sikeres küldése után.</summary>
    NincsIlyenKuldes,

    /// <summary>A DWH szerinti <c>B</c> későbbi a kliens összes ismert küldésénél.</summary>
    DwhElorebbTart,

    /// <summary>A kliens utolsó sikeres küldése későbbi napon ér véget, mint a DWH szerinti <c>B</c>.</summary>
    KliensElorebbTart,

    /// <summary>Az adatkörben ma már lefutott a megengedett számú automatikus egyeztetés (BR-59b).</summary>
    NapiKorlatElerve,

    /// <summary>Van futó vagy függő (1, 2, 3, 0) küldés (BR-51, BR-59d).</summary>
    FolyamatbanLevoKuldes,

    /// <summary>
    /// A DWH által igazolt küldésnek nincs tárolt checksumja: a lánc nem folytatható rá (BR-59a; pontosítás 0.25).
    /// </summary>
    HianyzoChecksum,
}

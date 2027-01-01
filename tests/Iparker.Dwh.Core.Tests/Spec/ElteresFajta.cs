namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>A leíró és a spec-dokumentum eltérésének fajtája (15.2).</summary>
internal enum ElteresFajta
{
    /// <summary>A spec szerinti állománynak nincs leírója.</summary>
    HianyzoAllomany,

    /// <summary>A leíró szerinti állomány nincs a specben.</summary>
    TobbletAllomany,

    /// <summary>A spec szerinti oszlop hiányzik a leíróból.</summary>
    HianyzoOszlop,

    /// <summary>A leíró oszlopa nincs a specben.</summary>
    TobbletOszlop,

    /// <summary>A közös oszlopok sorrendje eltér.</summary>
    Sorrend,

    /// <summary>Az adattípus vagy a formátum eltér.</summary>
    Tipus,

    /// <summary>Az elsődleges kulcshoz tartozás eltér.</summary>
    ElsodlegesKulcs,

    /// <summary>A deperszonalizálás eltér az üzleti melléklettől.</summary>
    Deperszon,

    /// <summary>A deperszonalizálás eltér a fieldMapping dokumentumtól.</summary>
    FieldMapping,
}

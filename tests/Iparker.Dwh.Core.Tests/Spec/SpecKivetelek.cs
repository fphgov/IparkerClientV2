namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>
/// A szándékos eltérések a spec-dokumentumoktól (15.2). Új tétel csak SPEC-hivatkozással kerülhet
/// ide; a teszt a feleslegessé vált tételt is jelzi.
/// </summary>
internal static class SpecKivetelek
{
    public static IReadOnlyList<SpecKivetel> Lista { get; } =
    [
        new("uzlet", "uzem", "egyeb_uzem_azon", ElteresFajta.Deperszon, "BR-04a, R-13: deperszonalizálás nélkül, mint a régi kliensben"),
        new("uzlet", "uzem", "egyeb_uzem_azon", ElteresFajta.FieldMapping, "BR-04a, R-13: deperszonalizálás nélkül, mint a régi kliensben"),
    ];
}

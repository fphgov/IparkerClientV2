namespace Iparker.Dwh.Core.Tests.Spec;

/// <summary>Egy eltérés a leíró és a spec között; az <see cref="Oszlop"/> üres, ha az állomány egészére vonatkozik.</summary>
internal sealed record SpecElteres(string Adatkor, string Allomany, string? Oszlop, ElteresFajta Fajta, string Leiras)
{
    public override string ToString() =>
        $"{Adatkor}/{Allomany}{(Oszlop is null ? string.Empty : "." + Oszlop)} [{Fajta}]: {Leiras}";
}

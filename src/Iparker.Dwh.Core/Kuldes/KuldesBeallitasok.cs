namespace Iparker.Dwh.Core.Kuldes;

/// <summary>
/// A feltöltés metaadatainak konfigurációból jövő értékei (SPEC 7.1, 10: <c>Dwh:Pir</c>, <c>Dwh:Felado</c>,
/// <c>Dwh:FajlVerzio</c>, <c>Dwh:DeperszonVerzio</c>).
/// </summary>
public sealed record KuldesBeallitasok
{
    /// <summary>Létrehozza a beállításokat.</summary>
    /// <param name="pir">A <c>pirCode</c> (jelenleg <c>735638</c>).</param>
    /// <param name="felado">A <c>felado</c> (jelenleg <c>735638</c>).</param>
    /// <param name="fajlVerzio">A <c>fajlVerzio</c> (jelenleg <c>1.0</c>).</param>
    /// <param name="deperszonVerzio">A <c>deperszonVerzio</c> (BR-54d).</param>
    /// <exception cref="ArgumentException">Valamelyik érték üres.</exception>
    public KuldesBeallitasok(string pir, string felado, string fajlVerzio, string deperszonVerzio)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pir);
        ArgumentException.ThrowIfNullOrWhiteSpace(felado);
        ArgumentException.ThrowIfNullOrWhiteSpace(fajlVerzio);
        ArgumentException.ThrowIfNullOrWhiteSpace(deperszonVerzio);
        Pir = pir;
        Felado = felado;
        FajlVerzio = fajlVerzio;
        DeperszonVerzio = deperszonVerzio;
    }

    /// <summary>A <c>pirCode</c>.</summary>
    public string Pir { get; }

    /// <summary>A <c>felado</c>.</summary>
    public string Felado { get; }

    /// <summary>A <c>fajlVerzio</c>, a konfigurációs szöveg; a decimálissá alakítás a SOAP kliensé (T-2.5).</summary>
    public string FajlVerzio { get; }

    /// <summary>A <c>deperszonVerzio</c>.</summary>
    public string DeperszonVerzio { get; }
}

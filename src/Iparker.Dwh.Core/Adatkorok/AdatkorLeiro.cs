namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>Egy adatkör (szállás, üzlet) állományainak leírása (BR-01, D-10, D-15).</summary>
public sealed class AdatkorLeiro
{
    /// <summary>Létrehozza és ellenőrzi a leírót.</summary>
    /// <param name="kod">Az adatkör kódja a csomag- és állománynevekben (<c>szallas</c>, <c>uzlet</c>).</param>
    /// <param name="adatkorId">A <c>KuldesLog.AdatkorId</c> értéke.</param>
    /// <param name="allomanyok">A <c>.dat</c> állományok; a napló generált (<see cref="NaploLeiro"/>).</param>
    public AdatkorLeiro(string kod, int adatkorId, IReadOnlyList<AllomanyLeiro> allomanyok)
    {
        ArgumentNullException.ThrowIfNull(allomanyok);

        if (!AllomanyLeiro.ErvenyesNev(kod))
        {
            throw new ArgumentException($"Érvénytelen adatkörkód: '{kod}' (BR-06a).", nameof(kod));
        }

        var ismetlodo = allomanyok.GroupBy(a => a.Nev, StringComparer.Ordinal).FirstOrDefault(g => g.Count() > 1);
        if (ismetlodo is not null)
        {
            throw new ArgumentException($"{kod}: ismétlődő állománynév: '{ismetlodo.Key}'.", nameof(allomanyok));
        }

        Kod = kod;
        AdatkorId = adatkorId;
        Allomanyok = allomanyok;
    }

    public string Kod { get; }

    public int AdatkorId { get; }

    public IReadOnlyList<AllomanyLeiro> Allomanyok { get; }

    public AllomanyLeiro Allomany(string nev) =>
        Allomanyok.FirstOrDefault(a => a.Nev == nev)
        ?? throw new ArgumentException($"{Kod}: nincs ilyen állomány: '{nev}'.", nameof(nev));
}

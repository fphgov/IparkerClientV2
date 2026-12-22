namespace Iparker.Dwh.Core.Adatkorok;

/// <summary>Mindig üresen küldött oszlop (a forrásban nincs megfelelője).</summary>
public sealed record UresForras : OszlopForras
{
    public static UresForras Ertek { get; } = new();
}

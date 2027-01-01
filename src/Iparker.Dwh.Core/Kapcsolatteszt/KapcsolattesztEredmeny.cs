using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;
using Iparker.Dwh.Core.Feladat;

namespace Iparker.Dwh.Core.Kapcsolatteszt;

/// <summary>
/// A kapcsolatteszt eredménye (FR-16): a <c>WorkerAllapot.UtolsoKapcsolatteszt</c> JSON-ja (SPEC 8.2, 0.27) és a
/// feladat lezárása.
/// </summary>
/// <param name="Idopont">A teszt kezdete, Europe/Budapest eltolással.</param>
/// <param name="KuldesFeladatId">A végrehajtott feladat.</param>
/// <param name="Lepesek">A lépések, a futás sorrendjében.</param>
public sealed partial record KapcsolattesztEredmeny(DateTimeOffset Idopont, int KuldesFeladatId, IReadOnlyList<LepesEredmeny> Lepesek)
{
    // A webes modul a szöveget jelenítené meg; az ékezetes betűk ne \u-kódolva kerüljenek a DB-be. A felület a
    // megjelenítéskor kódol (Blazor), ezért a HTML-re nem biztonságos karakterek engedése itt nem kockázat.
    private static readonly JsonContext _json = new(new JsonSerializerOptions
    {
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
        Converters = { new JsonStringEnumConverter<KapcsolattesztLepes>() },
    });

    /// <summary>Minden lépés rendben volt-e.</summary>
    public bool Rendben => Lepesek.All(l => l.Rendben);

    /// <summary>
    /// A JSON (0.27): <c>{"Idopont","KuldesFeladatId","Rendben","Lepesek":[{"Nev","Rendben","IdotartamMs","Uzenet"}]}</c>;
    /// az <c>Idopont</c> ISO 8601 eltolással, a <c>Nev</c> a <see cref="KapcsolattesztLepes"/> tagneve.
    /// </summary>
    public string Json() =>
        JsonSerializer.Serialize(new JsonForma(Idopont, KuldesFeladatId, Rendben, Lepesek), _json.JsonForma);

    /// <summary>A feladat lezárása: kész, ha minden lépés rendben volt, egyébként hibás; lépésenként egy rövid sor.</summary>
    public FeladatLezaras Lezaras()
    {
        var uzenet = string.Join("; ", Lepesek.Select(l => $"{l.Nev}: {(l.Rendben ? "rendben" : "HIBA")} ({l.IdotartamMs} ms) – {l.Uzenet}"));
        return Rendben ? FeladatLezaras.Kesz(uzenet) : FeladatLezaras.Hibas(uzenet);
    }

    internal sealed record JsonForma(DateTimeOffset Idopont, int KuldesFeladatId, bool Rendben, IReadOnlyList<LepesEredmeny> Lepesek);

    [JsonSerializable(typeof(JsonForma))]
    private sealed partial class JsonContext : JsonSerializerContext;
}

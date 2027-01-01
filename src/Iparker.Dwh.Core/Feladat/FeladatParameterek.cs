using System.Text.Json;
using System.Text.Json.Serialization;
using Iparker.Dwh.Core.Egyeztetes;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// A <c>KuldesFeladat.Parameterek</c> JSON beolvasása (8.2; a séma a rendszerterv „Integrációs szerződés” fejezetében).
/// A mezőnevek a <see cref="FeladatKeres"/> tagjai, betűre egyezően: <c>KuldesLogId</c>, <c>Tol</c>, <c>Ig</c>
/// (<c>yyyy-MM-dd</c>), <c>DwhForras</c> (az <see cref="IntervallumForrasa"/> tagneve) és <c>ElonezetFeladatId</c>.
/// Szigorú: ismeretlen mező, rossz típus vagy formai hiba esetén a feladat nem hajtható végre
/// (<see cref="FeladatHibaOka.HibasParameterek"/>), mert a szerződés eltérését jelzi. Hogy a típushoz melyik mező
/// tartozik, azt a <see cref="FeladatValidacio"/> dönti el.
/// </summary>
public static partial class FeladatParameterek
{
    /// <summary>
    /// A feladat kérése a kivett sorból, vagy <see langword="null"/>, ha a <c>Parameterek</c> nem olvasható.
    /// </summary>
    /// <param name="feladat">A kivett feladat.</param>
    /// <exception cref="ArgumentException">
    /// A <c>Tipus</c> vagy a <c>Forras</c> nem a 8.2 szerinti érték; a tábla CHECK kényszere ezt kizárja.
    /// </exception>
    public static FeladatKeres? Keres(KivettFeladat feladat)
    {
        ArgumentNullException.ThrowIfNull(feladat);
        var tipus = Enum.Parse<FeladatTipus>(feladat.Tipus, ignoreCase: false);
        var forras = Enum.Parse<FeladatForras>(feladat.Forras, ignoreCase: false);
        if (!Beolvas(feladat.Parameterek, out var p))
        {
            return null;
        }

        return new FeladatKeres(tipus, forras, feladat.AdatkorId, feladat.Indoklas, p.KuldesLogId, p.Tol, p.Ig, p.DwhForras, p.ElonezetFeladatId);
    }

    /// <summary>
    /// Beolvassa a JSON-t. Üres vagy <c>null</c> érték: nincs paraméter.
    /// </summary>
    /// <param name="json">A <c>Parameterek</c> oszlop tartalma.</param>
    /// <param name="ertekek">A beolvasott értékek; hiba esetén üres.</param>
    /// <returns>Igaz, ha a JSON a séma szerinti.</returns>
    public static bool Beolvas(string? json, out FeladatParameterErtekek ertekek)
    {
        ertekek = FeladatParameterErtekek.Ures;
        if (string.IsNullOrWhiteSpace(json))
        {
            return true;
        }

        try
        {
            var dto = JsonSerializer.Deserialize(json, ParameterJsonContext.Default.FeladatParameterErtekek);
            ertekek = dto ?? FeladatParameterErtekek.Ures;
            return true;
        }
        catch (JsonException)
        {
            // A szerződéstől eltérő JSON: a hívó HibasParameterek okkal zárja le a feladatot.
            return false;
        }
    }

    [JsonSourceGenerationOptions(
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        PropertyNameCaseInsensitive = false,
        NumberHandling = JsonNumberHandling.Strict,
        AllowDuplicateProperties = false)]
    [JsonSerializable(typeof(FeladatParameterErtekek))]
    private sealed partial class ParameterJsonContext : JsonSerializerContext;
}

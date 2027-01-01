using System.Text.Json;
using System.Text.Json.Serialization;

namespace Iparker.Dwh.Core.Feladat;

/// <summary>
/// Enum JSON-ban csak a tagnevével, betűre egyezően (rendszerterv „Integrációs szerződés”). A beépített
/// <see cref="JsonStringEnumConverter"/> a számot és a kis- és nagybetűben eltérő nevet is elfogadná, ami a szerződés
/// eltérését elfedné.
/// </summary>
/// <typeparam name="TEnum">Az enum típusa.</typeparam>
public sealed class SzigoruEnumKonverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"A(z) {typeof(TEnum).Name} értéke csak a tag neve lehet, szövegként.");
        }

        var nev = reader.GetString();
        foreach (var ertek in Enum.GetValues<TEnum>())
        {
            if (string.Equals(ertek.ToString(), nev, StringComparison.Ordinal))
            {
                return ertek;
            }
        }

        throw new JsonException($"Ismeretlen {typeof(TEnum).Name} érték.");
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.WriteStringValue(value.ToString());
    }
}

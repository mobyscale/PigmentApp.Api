using System.Text.Json;
using System.Text.Json.Serialization;

namespace PigmentApp.Api.Internal;

/// <summary>
/// Reads enum names case-insensitively and maps values this library does not know yet to
/// <c>default(TEnum)</c> (the <c>Unknown</c> member), so a new server-side value does not break deserialization.
/// </summary>
internal sealed class LenientEnumConverter<TEnum> : JsonConverter<TEnum>
    where TEnum : struct, Enum
{
    public override TEnum Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType != JsonTokenType.String)
        {
            throw new JsonException($"Expected a string for {typeof(TEnum).Name} but found {reader.TokenType}.");
        }

        var text = reader.GetString();

        // Enum.TryParse also accepts numeric strings, which the API never sends as enum values.
        return !string.IsNullOrEmpty(text) && !char.IsAsciiDigit(text[0]) && Enum.TryParse(text, ignoreCase: true, out TEnum value)
            ? value
            : default;
    }

    public override void Write(Utf8JsonWriter writer, TEnum value, JsonSerializerOptions options) =>
        writer.WriteStringValue(value.ToString());
}

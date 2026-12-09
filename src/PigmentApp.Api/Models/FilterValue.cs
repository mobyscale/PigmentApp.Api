using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace PigmentApp.Api.Models;

/// <summary>
/// A string, number or Boolean value in a <see cref="FilterCondition"/>.
/// Values convert implicitly, so you can write <c>FilterCondition.GreaterThan(10)</c>.
/// </summary>
[JsonConverter(typeof(FilterValueJsonConverter))]
public readonly struct FilterValue : IEquatable<FilterValue>
{
    private FilterValue(object value) => Value = value;

    /// <summary>The value: a <see cref="string"/>, <see cref="long"/>, <see cref="decimal"/>, <see cref="double"/> or <see cref="bool"/>.</summary>
    public object? Value { get; }

    /// <summary>Converts a string.</summary>
    public static implicit operator FilterValue(string value) => new(value ?? throw new ArgumentNullException(nameof(value)));

    /// <summary>Converts an integer.</summary>
    public static implicit operator FilterValue(int value) => new((long)value);

    /// <summary>Converts an integer.</summary>
    public static implicit operator FilterValue(long value) => new(value);

    /// <summary>Converts a decimal number.</summary>
    public static implicit operator FilterValue(decimal value) => new(value);

    /// <summary>Converts a floating-point number.</summary>
    public static implicit operator FilterValue(double value) => new(value);

    /// <summary>Converts a Boolean.</summary>
    public static implicit operator FilterValue(bool value) => new(value);

    /// <summary>Converts a date to an ISO 8601 string (<c>yyyy-MM-dd</c>).</summary>
    public static implicit operator FilterValue(DateOnly value) => new(value.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

    /// <summary>Converts a GUID, such as a dimension item ID.</summary>
    public static implicit operator FilterValue(Guid value) => new(value.ToString());

    /// <inheritdoc/>
    public bool Equals(FilterValue other) => Equals(Value, other.Value);

    /// <inheritdoc/>
    public override bool Equals(object? obj) => obj is FilterValue other && Equals(other);

    /// <inheritdoc/>
    public override int GetHashCode() => Value?.GetHashCode() ?? 0;

    /// <inheritdoc/>
    public override string ToString() => Convert.ToString(Value, CultureInfo.InvariantCulture) ?? string.Empty;

    /// <summary>Compares two values for equality.</summary>
    public static bool operator ==(FilterValue left, FilterValue right) => left.Equals(right);

    /// <summary>Compares two values for inequality.</summary>
    public static bool operator !=(FilterValue left, FilterValue right) => !left.Equals(right);

    internal sealed class FilterValueJsonConverter : JsonConverter<FilterValue>
    {
        public override FilterValue Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options) => reader.TokenType switch
        {
            JsonTokenType.String => reader.GetString()!,
            JsonTokenType.True => true,
            JsonTokenType.False => false,
            JsonTokenType.Number when reader.TryGetInt64(out var integer) => integer,
            JsonTokenType.Number => reader.GetDecimal(),
            _ => throw new JsonException($"A filter value must be a string, number or Boolean, not {reader.TokenType}."),
        };

        public override void Write(Utf8JsonWriter writer, FilterValue value, JsonSerializerOptions options)
        {
            switch (value.Value)
            {
                case string text: writer.WriteStringValue(text); break;
                case long integer: writer.WriteNumberValue(integer); break;
                case decimal number: writer.WriteNumberValue(number); break;
                case double number: writer.WriteNumberValue(number); break;
                case bool flag: writer.WriteBooleanValue(flag); break;
                default: writer.WriteNullValue(); break;
            }
        }
    }
}

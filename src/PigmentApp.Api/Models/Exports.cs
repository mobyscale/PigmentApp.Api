using System.Text.Json.Serialization;

namespace PigmentApp.Api.Models;

/// <summary>Options for a list export.</summary>
public sealed record ListExportRequest
{
    /// <summary>
    /// The technical names of the properties to export, in column order.
    /// When <see langword="null"/>, all properties are exported, ordered by technical name.
    /// </summary>
    public IReadOnlyList<string>? PropertyTechnicalNames { get; init; }

    /// <summary>The list items to export. When <see langword="null"/> or empty, all items are exported.</summary>
    [JsonPropertyName("listFilter")]
    public IReadOnlyList<Guid>? ItemIds { get; init; }

    /// <summary>Filters on property values.</summary>
    public IReadOnlyList<PropertyFilter>? PropertyFilters { get; init; }

    /// <summary>When <see langword="true"/>, the CSV header uses display names instead of technical names.</summary>
    public bool? FriendlyHeaders { get; init; }

    /// <summary>The date format. The API uses <see cref="ExportDateFormat.Iso8601"/> when this is not set.</summary>
    public ExportDateFormat? DateFormat { get; init; }

    /// <summary>The field delimiter. The API uses <see cref="ExportCsvDelimiter.Semicolon"/> when this is not set.</summary>
    public ExportCsvDelimiter? FieldDelimiter { get; init; }

    /// <summary>The decimal separator. The API uses <see cref="ExportDecimalSeparator.Dot"/> when this is not set.</summary>
    public ExportDecimalSeparator? DecimalSeparator { get; init; }

    /// <summary>The file encoding.</summary>
    public ExportFileEncoding? Encoding { get; init; }
}

/// <summary>Options for a metric export.</summary>
public sealed record MetricExportRequest
{
    /// <summary>
    /// The scenarios to export. When <see langword="null"/> or empty, only the default scenario is exported
    /// and the CSV has no scenario column.
    /// </summary>
    public IReadOnlyList<Guid>? Scenarios { get; init; }

    /// <summary>A filter on dimension items and metric values.</summary>
    public ExportFilter? ExportFilter { get; init; }

    /// <summary>Dimension filters. Use <see cref="ExportFilter"/> instead.</summary>
    [Obsolete("Use ExportFilter instead. When both are set, the API combines them with AND.")]
    public IReadOnlyList<DimensionFilter>? Filters { get; init; }

    /// <summary>When <see langword="true"/>, the CSV header uses display names instead of technical names.</summary>
    public bool? FriendlyHeaders { get; init; }

    /// <summary>The date format. The API uses <see cref="ExportDateFormat.Iso8601"/> when this is not set.</summary>
    public ExportDateFormat? DateFormat { get; init; }

    /// <summary>The field delimiter. The API uses <see cref="ExportCsvDelimiter.Semicolon"/> when this is not set.</summary>
    public ExportCsvDelimiter? FieldDelimiter { get; init; }

    /// <summary>The decimal separator. The API uses <see cref="ExportDecimalSeparator.Dot"/> when this is not set.</summary>
    public ExportDecimalSeparator? DecimalSeparator { get; init; }

    /// <summary>The file encoding.</summary>
    public ExportFileEncoding? Encoding { get; init; }
}

/// <summary>Options for a table export.</summary>
public sealed record TableExportRequest
{
    /// <summary>The metrics of the table to export. When <see langword="null"/>, all metrics are exported.</summary>
    public IReadOnlyList<Guid>? Metrics { get; init; }

    /// <summary>
    /// The scenarios to export. When <see langword="null"/> or empty, only the default scenario is exported
    /// and the CSV has no scenario column.
    /// </summary>
    public IReadOnlyList<Guid>? Scenarios { get; init; }

    /// <summary>
    /// The CSV columns, in order. When <see langword="null"/>, the CSV has one column for each metric and
    /// for each metric dimension, in a fixed order.
    /// </summary>
    public IReadOnlyList<ExportField>? Fields { get; init; }

    /// <summary>A filter on dimension items and metric values.</summary>
    public ExportFilter? ExportFilter { get; init; }

    /// <summary>Dimension filters. Use <see cref="ExportFilter"/> instead.</summary>
    [Obsolete("Use ExportFilter instead. When both are set, the API combines them with AND.")]
    public IReadOnlyList<DimensionFilter>? Filters { get; init; }

    /// <summary>When <see langword="true"/>, the CSV header uses display names instead of technical names.</summary>
    public bool? FriendlyHeaders { get; init; }

    /// <summary>The date format. The API uses <see cref="ExportDateFormat.Iso8601"/> when this is not set.</summary>
    public ExportDateFormat? DateFormat { get; init; }

    /// <summary>The field delimiter. The API uses <see cref="ExportCsvDelimiter.Semicolon"/> when this is not set.</summary>
    public ExportCsvDelimiter? FieldDelimiter { get; init; }

    /// <summary>The decimal separator. The API uses <see cref="ExportDecimalSeparator.Dot"/> when this is not set.</summary>
    public ExportDecimalSeparator? DecimalSeparator { get; init; }

    /// <summary>The file encoding.</summary>
    public ExportFileEncoding? Encoding { get; init; }
}

/// <summary>A column in a table export.</summary>
public sealed record ExportField
{
    /// <summary>
    /// The metric ID for <see cref="ExportFieldType.ValueField"/>, the dimension ID for
    /// <see cref="ExportFieldType.DimensionField"/>, or <see langword="null"/> for <see cref="ExportFieldType.ScenarioField"/>.
    /// Metric IDs must come from the live application, also when only snapshot scenarios are exported.
    /// </summary>
    public Guid? SourceId { get; init; }

    /// <summary>The field type.</summary>
    public ExportFieldType Type { get; init; }

    /// <summary>A header name that replaces the default one.</summary>
    public string? DisplayName { get; init; }

    /// <summary>
    /// The technical name of the dimension property to export. When not set, the default property is used.
    /// Properties of type Dimension, Permissions or AccessRights cannot be exported.
    /// </summary>
    public string? DisplayPropertyTechnicalName { get; init; }

    /// <summary>Creates a column with the items of a dimension.</summary>
    public static ExportField Dimension(Guid dimensionId, string? displayName = null, string? displayPropertyTechnicalName = null) =>
        new() { Type = ExportFieldType.DimensionField, SourceId = dimensionId, DisplayName = displayName, DisplayPropertyTechnicalName = displayPropertyTechnicalName };

    /// <summary>Creates a column with the values of a metric.</summary>
    public static ExportField Value(Guid metricId, string? displayName = null, string? displayPropertyTechnicalName = null) =>
        new() { Type = ExportFieldType.ValueField, SourceId = metricId, DisplayName = displayName, DisplayPropertyTechnicalName = displayPropertyTechnicalName };

    /// <summary>Creates a column with the scenario names.</summary>
    public static ExportField Scenario(string? displayName = null) =>
        new() { Type = ExportFieldType.ScenarioField, DisplayName = displayName };
}

/// <summary>The type of a table export column.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExportFieldType>))]
public enum ExportFieldType
{
    /// <summary>The items of a dimension.</summary>
    DimensionField,

    /// <summary>The scenario names.</summary>
    ScenarioField,

    /// <summary>The values of a metric.</summary>
    ValueField,
}

/// <summary>
/// A filter for metric and table exports. Combine filters with <see cref="And"/> and <see cref="Or"/>.
/// </summary>
/// <example>
/// <code>
/// ExportFilter.And(
///     ExportFilter.Dimension(countryId, franceId, germanyId),
///     ExportFilter.Value(revenueId, FilterCondition.GreaterThan(1000)))
/// </code>
/// </example>
public sealed record ExportFilter
{
    /// <summary>The filter type. Only the property that matches the type is set.</summary>
    public ExportFilterType Type { get; init; }

    /// <summary>The filters to combine with AND, when <see cref="Type"/> is <see cref="ExportFilterType.And"/>.</summary>
    [JsonPropertyName("and")]
    public IReadOnlyList<ExportFilter>? AndFilters { get; init; }

    /// <summary>The filters to combine with OR, when <see cref="Type"/> is <see cref="ExportFilterType.Or"/>.</summary>
    [JsonPropertyName("or")]
    public IReadOnlyList<ExportFilter>? OrFilters { get; init; }

    /// <summary>The dimension filter, when <see cref="Type"/> is <see cref="ExportFilterType.Dimension"/>.</summary>
    [JsonPropertyName("dimension")]
    public DimensionFilter? DimensionFilter { get; init; }

    /// <summary>The metric value filter, when <see cref="Type"/> is <see cref="ExportFilterType.Value"/>.</summary>
    [JsonPropertyName("value")]
    public ValueFilter? ValueFilter { get; init; }

    /// <summary>Creates a filter that matches rows that match all of the given filters.</summary>
    public static ExportFilter And(params ExportFilter[] filters) =>
        new() { Type = ExportFilterType.And, AndFilters = RequireAny(filters) };

    /// <summary>Creates a filter that matches rows that match one or more of the given filters.</summary>
    public static ExportFilter Or(params ExportFilter[] filters) =>
        new() { Type = ExportFilterType.Or, OrFilters = RequireAny(filters) };

    /// <summary>Creates a filter that keeps only the given items of a dimension.</summary>
    public static ExportFilter Dimension(Guid dimensionId, params Guid[] itemIds) =>
        new() { Type = ExportFilterType.Dimension, DimensionFilter = new DimensionFilter { DimensionId = dimensionId, ModalityIds = RequireAny(itemIds) } };

    /// <summary>Creates a filter on the values of a metric.</summary>
    public static ExportFilter Value(Guid metricId, FilterCondition condition)
    {
        ArgumentNullException.ThrowIfNull(condition);
        return new() { Type = ExportFilterType.Value, ValueFilter = new ValueFilter { MetricId = metricId, Condition = condition } };
    }

    // The API behavior for empty lists is undefined, so reject them here.
    private static T[] RequireAny<T>(IEnumerable<T> values, [System.Runtime.CompilerServices.CallerArgumentExpression(nameof(values))] string? name = null)
    {
        ArgumentNullException.ThrowIfNull(values, name);
        var array = values.ToArray();
        return array.Length > 0 ? array : throw new ArgumentException("Supply at least one value.", name);
    }
}

/// <summary>The type of an <see cref="ExportFilter"/>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExportFilterType>))]
public enum ExportFilterType
{
    /// <summary>All child filters must match.</summary>
    And,

    /// <summary>One or more child filters must match.</summary>
    Or,

    /// <summary>A filter on dimension items.</summary>
    Dimension,

    /// <summary>A filter on metric values.</summary>
    Value,
}

/// <summary>
/// A filter on the items of a dimension. It applies only to rows where the dimension is defined.
/// </summary>
public sealed record DimensionFilter
{
    /// <summary>The dimension list ID.</summary>
    public Guid DimensionId { get; init; }

    /// <summary>The items to keep. Do not send an empty list; omit the filter to keep all items.</summary>
    public IReadOnlyList<Guid> ModalityIds { get; init; } = [];
}

/// <summary>
/// A filter on the values of a metric. It applies only to rows where all dimensions of the metric are defined.
/// </summary>
public sealed record ValueFilter
{
    /// <summary>The metric ID.</summary>
    public Guid MetricId { get; init; }

    /// <summary>The condition that the metric value must match.</summary>
    public FilterCondition Condition { get; init; } = FilterCondition.IsNotBlank();
}

/// <summary>A filter on the values of a list property.</summary>
public sealed record PropertyFilter
{
    /// <summary>The technical name of the property.</summary>
    public string PropertyTechnicalName { get; init; } = string.Empty;

    /// <summary>The dimension items to keep.</summary>
    public IReadOnlyList<Guid> ModalityIds { get; init; } = [];
}

/// <summary>
/// A condition on a metric value. Use the factory methods, which set <see cref="Value"/> or
/// <see cref="Values"/> as the condition type requires.
/// </summary>
public sealed record FilterCondition
{
    /// <summary>The condition type.</summary>
    public FilterConditionType Type { get; init; }

    /// <summary>The value to compare to. It must have the same type as the metric.</summary>
    public FilterValue? Value { get; init; }

    /// <summary>The values to compare to, for <see cref="FilterConditionType.In"/> and <see cref="FilterConditionType.NotIn"/>.</summary>
    public IReadOnlyList<FilterValue>? Values { get; init; }

    /// <summary>Matches values that are less than <paramref name="value"/>.</summary>
    public static FilterCondition LessThan(FilterValue value) => new() { Type = FilterConditionType.LessThan, Value = value };

    /// <summary>Matches values that are less than or equal to <paramref name="value"/>.</summary>
    public static FilterCondition LessThanOrEqual(FilterValue value) => new() { Type = FilterConditionType.LessThanOrEqual, Value = value };

    /// <summary>Matches values that are equal to <paramref name="value"/>.</summary>
    public static FilterCondition Equal(FilterValue value) => new() { Type = FilterConditionType.Equal, Value = value };

    /// <summary>Matches values that are not equal to <paramref name="value"/>.</summary>
    public static FilterCondition NotEqual(FilterValue value) => new() { Type = FilterConditionType.NotEqual, Value = value };

    /// <summary>Matches values that are greater than <paramref name="value"/>.</summary>
    public static FilterCondition GreaterThan(FilterValue value) => new() { Type = FilterConditionType.GreaterThan, Value = value };

    /// <summary>Matches values that are greater than or equal to <paramref name="value"/>.</summary>
    public static FilterCondition GreaterThanOrEqual(FilterValue value) => new() { Type = FilterConditionType.GreaterThanOrEqual, Value = value };

    /// <summary>Matches values that are not blank.</summary>
    public static FilterCondition IsNotBlank() => new() { Type = FilterConditionType.IsNotBlank };

    /// <summary>Matches values that are one of <paramref name="values"/>. Only for metrics of type dimension.</summary>
    public static FilterCondition In(params FilterValue[] values) => new() { Type = FilterConditionType.In, Values = values };

    /// <summary>Matches values that are not one of <paramref name="values"/>. Only for metrics of type dimension.</summary>
    public static FilterCondition NotIn(params FilterValue[] values) => new() { Type = FilterConditionType.NotIn, Values = values };
}

/// <summary>The type of a <see cref="FilterCondition"/>.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<FilterConditionType>))]
public enum FilterConditionType
{
    /// <summary>Less than.</summary>
    LessThan,

    /// <summary>Less than or equal.</summary>
    LessThanOrEqual,

    /// <summary>Equal.</summary>
    Equal,

    /// <summary>Not equal.</summary>
    NotEqual,

    /// <summary>Greater than.</summary>
    GreaterThan,

    /// <summary>Greater than or equal.</summary>
    GreaterThanOrEqual,

    /// <summary>Not blank.</summary>
    IsNotBlank,

    /// <summary>One of a set of values.</summary>
    In,

    /// <summary>Not one of a set of values.</summary>
    NotIn,
}

/// <summary>The date format of an export.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExportDateFormat>))]
public enum ExportDateFormat
{
    /// <summary>Not recommended. Dates look like <c>01/21/2054</c> or <c>10/12/2024 00:00:00 +00:00</c>.</summary>
    Legacy,

    /// <summary>Dates look like <c>2054-01-21</c>.</summary>
    Iso8601,
}

/// <summary>The CSV field delimiter of an export.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExportCsvDelimiter>))]
public enum ExportCsvDelimiter
{
    /// <summary>Semicolon (<c>;</c>).</summary>
    Semicolon,

    /// <summary>Comma (<c>,</c>).</summary>
    Comma,
}

/// <summary>The decimal separator of an export.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExportDecimalSeparator>))]
public enum ExportDecimalSeparator
{
    /// <summary>Comma (<c>,</c>).</summary>
    Comma,

    /// <summary>Dot (<c>.</c>).</summary>
    Dot,
}

/// <summary>The file encoding of an export.</summary>
[JsonConverter(typeof(JsonStringEnumConverter<ExportFileEncoding>))]
public enum ExportFileEncoding
{
    /// <summary>UTF-8 with a byte order mark.</summary>
    Utf8WithBom,

    /// <summary>UTF-8 without a byte order mark.</summary>
    Utf8WithoutBom,
}

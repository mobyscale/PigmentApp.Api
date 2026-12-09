using System.Text.Json;
using PigmentApp.Api.Models;

namespace PigmentApp.Api.Tests;

public class ExportFilterSerializationTests
{
    private static readonly Guid MetricId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid DimensionId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid ItemId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");

    private static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
    };

    private static string Serialize<T>(T value) => JsonSerializer.Serialize(value, Options);

    [Fact]
    public void And_ProducesAndShape()
    {
        var filter = ExportFilter.And(ExportFilter.Dimension(DimensionId, ItemId));

        Assert.Equal(
            $$$$"""{"type":"And","and":[{"type":"Dimension","dimension":{"dimensionId":"{{{{DimensionId}}}}","modalityIds":["{{{{ItemId}}}}"]}}]}""",
            Serialize(filter));
    }

    [Fact]
    public void Or_ProducesOrShape()
    {
        var filter = ExportFilter.Or(ExportFilter.Dimension(DimensionId, ItemId), ExportFilter.Dimension(DimensionId, ItemId));

        var json = Serialize(filter);

        Assert.StartsWith("""{"type":"Or","or":[""", json);
        Assert.DoesNotContain("\"and\"", json);
    }

    [Fact]
    public void Value_GreaterThan_ProducesValueShape()
    {
        var filter = ExportFilter.Value(MetricId, FilterCondition.GreaterThan(10));

        Assert.Equal(
            $$$$"""{"type":"Value","value":{"metricId":"{{{{MetricId}}}}","condition":{"type":"GreaterThan","value":10}}}""",
            Serialize(filter));
    }

    [Fact]
    public void Dimension_ProducesDimensionShape()
    {
        var filter = ExportFilter.Dimension(DimensionId, ItemId);

        Assert.Equal(
            $$$$"""{"type":"Dimension","dimension":{"dimensionId":"{{{{DimensionId}}}}","modalityIds":["{{{{ItemId}}}}"]}}""",
            Serialize(filter));
    }

    [Fact]
    public void NestedAndOr_Serializes()
    {
        var filter = ExportFilter.And(
            ExportFilter.Or(ExportFilter.Value(MetricId, FilterCondition.IsNotBlank())),
            ExportFilter.Dimension(DimensionId, ItemId));

        var json = Serialize(filter);

        Assert.StartsWith("{\"type\":\"And\",\"and\":[{\"type\":\"Or\",\"or\":[{\"type\":\"Value\"", json);
    }

    [Fact]
    public void In_WritesValuesAndNotValue()
    {
        var json = Serialize(FilterCondition.In("a", 2, true));

        Assert.Equal("""{"type":"In","values":["a",2,true]}""", json);
        Assert.DoesNotContain("\"value\"", json);
    }

    [Fact]
    public void NotIn_WritesValues()
    {
        Assert.Equal("""{"type":"NotIn","values":[1,2]}""", Serialize(FilterCondition.NotIn(1, 2)));
    }

    [Fact]
    public void IsNotBlank_WritesNeitherValueNorValues()
    {
        Assert.Equal("""{"type":"IsNotBlank"}""", Serialize(FilterCondition.IsNotBlank()));
    }

    [Theory]
    [InlineData(FilterConditionType.LessThan)]
    [InlineData(FilterConditionType.LessThanOrEqual)]
    [InlineData(FilterConditionType.Equal)]
    [InlineData(FilterConditionType.NotEqual)]
    [InlineData(FilterConditionType.GreaterThan)]
    [InlineData(FilterConditionType.GreaterThanOrEqual)]
    public void ComparisonConditions_WriteTypeAndSingleValue(FilterConditionType type)
    {
        FilterCondition condition = type switch
        {
            FilterConditionType.LessThan => FilterCondition.LessThan(5),
            FilterConditionType.LessThanOrEqual => FilterCondition.LessThanOrEqual(5),
            FilterConditionType.Equal => FilterCondition.Equal(5),
            FilterConditionType.NotEqual => FilterCondition.NotEqual(5),
            FilterConditionType.GreaterThan => FilterCondition.GreaterThan(5),
            _ => FilterCondition.GreaterThanOrEqual(5),
        };

        Assert.Equal(type, condition.Type);
        Assert.Equal($$"""{"type":"{{type}}","value":5}""", Serialize(condition));
    }

    [Fact]
    public void FilterValue_String_WritesJsonString()
    {
        Assert.Equal("\"abc\"", Serialize<FilterValue>("abc"));
    }

    [Fact]
    public void FilterValue_Integer_WritesJsonNumberWithoutFraction()
    {
        Assert.Equal("42", Serialize<FilterValue>(42));
        Assert.Equal("9999999999", Serialize<FilterValue>(9999999999L));
    }

    [Fact]
    public void FilterValue_Decimal_WritesJsonNumberWithFraction()
    {
        Assert.Equal("1.5", Serialize<FilterValue>(1.5m));
    }

    [Fact]
    public void FilterValue_Boolean_WritesJsonBoolean()
    {
        Assert.Equal("true", Serialize<FilterValue>(true));
        Assert.Equal("false", Serialize<FilterValue>(false));
    }

    [Fact]
    public void FilterValue_DateOnlyAndGuid_WriteStrings()
    {
        Assert.Equal("\"2024-05-01\"", Serialize<FilterValue>(new DateOnly(2024, 5, 1)));
        Assert.Equal($"\"{ItemId}\"", Serialize<FilterValue>(ItemId));
    }

    [Fact]
    public void FilterValue_Read_MapsTokenTypes()
    {
        Assert.Equal((FilterValue)"x", JsonSerializer.Deserialize<FilterValue>("\"x\"", Options));
        Assert.Equal((FilterValue)7, JsonSerializer.Deserialize<FilterValue>("7", Options));
        Assert.Equal((FilterValue)7.25m, JsonSerializer.Deserialize<FilterValue>("7.25", Options));
        Assert.Equal((FilterValue)true, JsonSerializer.Deserialize<FilterValue>("true", Options));
    }

    [Fact]
    public void FilterValue_Read_RejectsObjects()
    {
        Assert.Throws<JsonException>(() => JsonSerializer.Deserialize<FilterValue>("{}", Options));
    }

    [Fact]
    public void FilterValue_NullString_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => (FilterValue)(string)null!);
    }

    [Fact]
    public void ExportField_Factories_SetTypeAndSource()
    {
        var dimension = ExportField.Dimension(DimensionId, "D", "Name");
        var value = ExportField.Value(MetricId);
        var scenario = ExportField.Scenario("S");

        Assert.Equal(ExportFieldType.DimensionField, dimension.Type);
        Assert.Equal(DimensionId, dimension.SourceId);
        Assert.Equal("Name", dimension.DisplayPropertyTechnicalName);
        Assert.Equal(ExportFieldType.ValueField, value.Type);
        Assert.Equal(MetricId, value.SourceId);
        Assert.Equal(ExportFieldType.ScenarioField, scenario.Type);
        Assert.Null(scenario.SourceId);
    }
}

using System.Text;
using PigmentApp.Api.Models;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class ExportsClientTests
{
    private static readonly Guid Id = Guid.Parse("cccccccc-cccc-cccc-cccc-cccccccccccc");
    private static readonly Guid MetricId = Guid.Parse("dddddddd-dddd-dddd-dddd-dddddddddddd");
    private static readonly Guid DimensionId = Guid.Parse("eeeeeeee-eeee-eeee-eeee-eeeeeeeeeeee");
    private static readonly Guid ItemId = Guid.Parse("ffffffff-ffff-ffff-ffff-ffffffffffff");
    private const string CsvText = "A;B\n1;2\n";

    private static StubHttpHandler CsvHandler() => new(_ => StubHttpHandler.Csv(CsvText));

    private static async Task<string> ReadAsync(Stream stream)
    {
        using (stream)
        using (var reader = new StreamReader(stream, Encoding.UTF8))
        {
            return await reader.ReadToEndAsync();
        }
    }

    private static void AssertCsvRequest(RecordedRequest request, HttpMethod method, string url)
    {
        Assert.Equal(method, request.Method);
        Assert.Equal(url, request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal("text/csv", request.Header("Accept"));
    }

    [Fact]
    public async Task ExportViewAsync_SendsGetAndReturnsCsvStream()
    {
        var handler = CsvHandler();

        var stream = await TestClient.Create(handler).Exports.ExportViewAsync(Id);

        AssertCsvRequest(handler.Single, HttpMethod.Get, $"https://pigment.app/api/v1/export/view/{Id}");
        Assert.Null(handler.Single.BodyBytes);
        Assert.True(stream.CanRead);
        Assert.Equal(CsvText, await ReadAsync(stream));
    }

    [Fact]
    public async Task ExportViewAsStringAsync_ReturnsCsvString()
    {
        var handler = CsvHandler();

        var csv = await TestClient.Create(handler).Exports.ExportViewAsStringAsync(Id);

        AssertCsvRequest(handler.Single, HttpMethod.Get, $"https://pigment.app/api/v1/export/view/{Id}");
        Assert.Equal(CsvText, csv);
    }

    [Theory]
    [InlineData(ExportCsvDelimiter.Comma, "Comma")]
    [InlineData(ExportCsvDelimiter.Semicolon, "Semicolon")]
    public async Task ExportViewAsync_WithDelimiter_SendsFieldDelimiterQuery(ExportCsvDelimiter delimiter, string wire)
    {
        var handler = CsvHandler();

        using var stream = await TestClient.Create(handler).Exports.ExportViewAsync(Id, delimiter);

        AssertCsvRequest(handler.Single, HttpMethod.Get, $"https://pigment.app/api/v1/export/view/{Id}?fieldDelimiter={wire}");
    }

    [Fact]
    public async Task ExportViewAsStringAsync_WithDelimiter_SendsFieldDelimiterQuery()
    {
        var handler = CsvHandler();

        await TestClient.Create(handler).Exports.ExportViewAsStringAsync(Id, ExportCsvDelimiter.Comma);

        Assert.Equal($"https://pigment.app/api/v1/export/view/{Id}?fieldDelimiter=Comma", handler.Single.Uri.ToString());
    }

    [Fact]
    public async Task ExportListAsync_NullRequest_SendsEmptyJsonObject()
    {
        var handler = CsvHandler();

        var stream = await TestClient.Create(handler).Exports.ExportListAsync(Id);

        AssertCsvRequest(handler.Single, HttpMethod.Post, $"https://pigment.app/api/v1/export/list/{Id}");
        Assert.Equal("{}", handler.Single.Body);
        Assert.StartsWith("application/json", handler.Single.ContentHeader("Content-Type"));
        Assert.Equal(CsvText, await ReadAsync(stream));
    }

    [Fact]
    public async Task ExportListAsStringAsync_SerializesAllPropertiesCamelCase()
    {
        var handler = CsvHandler();
        var request = new ListExportRequest
        {
            PropertyTechnicalNames = ["Name", "Code"],
            ItemIds = [ItemId],
            PropertyFilters = [new PropertyFilter { PropertyTechnicalName = "Region", ModalityIds = [ItemId] }],
            FriendlyHeaders = true,
            DateFormat = ExportDateFormat.Iso8601,
            FieldDelimiter = ExportCsvDelimiter.Comma,
            DecimalSeparator = ExportDecimalSeparator.Dot,
            Encoding = ExportFileEncoding.Utf8WithoutBom,
        };

        var csv = await TestClient.Create(handler).Exports.ExportListAsStringAsync(Id, request);

        AssertCsvRequest(handler.Single, HttpMethod.Post, $"https://pigment.app/api/v1/export/list/{Id}");
        Assert.Equal(
            $$"""{"propertyTechnicalNames":["Name","Code"],"listFilter":["{{ItemId}}"],"propertyFilters":[{"propertyTechnicalName":"Region","modalityIds":["{{ItemId}}"]}],"friendlyHeaders":true,"dateFormat":"Iso8601","fieldDelimiter":"Comma","decimalSeparator":"Dot","encoding":"Utf8WithoutBom"}""",
            handler.Single.Body);
        Assert.Equal(CsvText, csv);
    }

    [Fact]
    public async Task ExportListAsync_ItemIds_SerializeAsListFilter()
    {
        var handler = CsvHandler();

        using var stream = await TestClient.Create(handler).Exports.ExportListAsync(Id, new ListExportRequest { ItemIds = [ItemId] });

        Assert.Equal($$"""{"listFilter":["{{ItemId}}"]}""", handler.Single.Body);
    }

    [Fact]
    public async Task ExportMetricAsync_NullRequest_SendsEmptyJsonObject()
    {
        var handler = CsvHandler();

        var stream = await TestClient.Create(handler).Exports.ExportMetricAsync(MetricId);

        AssertCsvRequest(handler.Single, HttpMethod.Post, $"https://pigment.app/api/v1/export/metric/{MetricId}");
        Assert.Equal("{}", handler.Single.Body);
        Assert.Equal(CsvText, await ReadAsync(stream));
    }

    [Fact]
    public async Task ExportMetricAsStringAsync_SerializesFilterAndOptions()
    {
        var handler = CsvHandler();
        var request = new MetricExportRequest
        {
            Scenarios = [ItemId],
            ExportFilter = ExportFilter.And(
                ExportFilter.Dimension(DimensionId, ItemId),
                ExportFilter.Value(MetricId, FilterCondition.GreaterThan(10))),
            FriendlyHeaders = false,
        };

        var csv = await TestClient.Create(handler).Exports.ExportMetricAsStringAsync(MetricId, request);

        AssertCsvRequest(handler.Single, HttpMethod.Post, $"https://pigment.app/api/v1/export/metric/{MetricId}");
        Assert.Equal(
            $$$$"""{"scenarios":["{{{{ItemId}}}}"],"exportFilter":{"type":"And","and":[{"type":"Dimension","dimension":{"dimensionId":"{{{{DimensionId}}}}","modalityIds":["{{{{ItemId}}}}"]}},{"type":"Value","value":{"metricId":"{{{{MetricId}}}}","condition":{"type":"GreaterThan","value":10}}}]},"friendlyHeaders":false}""",
            handler.Single.Body);
        Assert.Equal(CsvText, csv);
    }

    [Fact]
    public async Task ExportTableAsync_NullRequest_SendsEmptyJsonObject()
    {
        var handler = CsvHandler();

        var stream = await TestClient.Create(handler).Exports.ExportTableAsync(Id);

        AssertCsvRequest(handler.Single, HttpMethod.Post, $"https://pigment.app/api/v1/export/table/{Id}");
        Assert.Equal("{}", handler.Single.Body);
        Assert.Equal(CsvText, await ReadAsync(stream));
    }

    [Fact]
    public async Task ExportTableAsStringAsync_SerializesFieldsAndMetrics()
    {
        var handler = CsvHandler();
        var request = new TableExportRequest
        {
            Metrics = [MetricId],
            Scenarios = [ItemId],
            Fields =
            [
                ExportField.Dimension(DimensionId, "Region", "Name"),
                ExportField.Value(MetricId, "Revenue"),
                ExportField.Scenario("Scenario"),
            ],
            ExportFilter = ExportFilter.Or(ExportFilter.Dimension(DimensionId, ItemId)),
        };

        var csv = await TestClient.Create(handler).Exports.ExportTableAsStringAsync(Id, request);

        AssertCsvRequest(handler.Single, HttpMethod.Post, $"https://pigment.app/api/v1/export/table/{Id}");
        Assert.Equal(
            $$$$"""{"metrics":["{{{{MetricId}}}}"],"scenarios":["{{{{ItemId}}}}"],"fields":[{"sourceId":"{{{{DimensionId}}}}","type":"DimensionField","displayName":"Region","displayPropertyTechnicalName":"Name"},{"sourceId":"{{{{MetricId}}}}","type":"ValueField","displayName":"Revenue"},{"type":"ScenarioField","displayName":"Scenario"}],"exportFilter":{"type":"Or","or":[{"type":"Dimension","dimension":{"dimensionId":"{{{{DimensionId}}}}","modalityIds":["{{{{ItemId}}}}"]}}]}}""",
            handler.Single.Body);
        Assert.Equal(CsvText, csv);
    }

    [Fact]
    public async Task ExportMetricAsync_ServerError_ThrowsPigmentApiException()
    {
        var handler = new StubHttpHandler(_ => StubHttpHandler.Json("""{"message":"no"}""", System.Net.HttpStatusCode.Forbidden));

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Exports.ExportMetricAsync(MetricId));

        Assert.Equal(System.Net.HttpStatusCode.Forbidden, ex.StatusCode);
    }

    [Fact]
    public void ExportFilter_And_WithoutFilters_Throws()
    {
        Assert.Throws<ArgumentException>(() => ExportFilter.And());
    }

    [Fact]
    public void ExportFilter_Or_WithoutFilters_Throws()
    {
        Assert.Throws<ArgumentException>(() => ExportFilter.Or());
    }

    [Fact]
    public void ExportFilter_Dimension_WithoutItems_Throws()
    {
        Assert.Throws<ArgumentException>(() => ExportFilter.Dimension(DimensionId));
    }

    [Fact]
    public void ExportFilter_Value_NullCondition_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => ExportFilter.Value(MetricId, null!));
    }
}

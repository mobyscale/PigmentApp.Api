using System.Net;
using System.Text;
using PigmentApp.Api.Models;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class ImportsClientTests
{
    private static readonly Guid ConfigId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
    private static readonly Guid ImportId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    private static readonly string ResultJson = $$"""{"importId":"{{ImportId}}"}""";
    private const string Csv = "Name,Amount\nAcme,10\nÉtoile,20\n";

    private static string StatusJson(string status) =>
        $$"""{"importId":"{{ImportId}}","createdAt":"2024-05-01T10:00:00Z","importStatus":"{{status}}"}""";

    [Fact]
    public async Task PushCsvAsync_String_SendsCsvBody()
    {
        var handler = StubHttpHandler.WithJson(ResultJson);

        var result = await TestClient.Create(handler).Imports.PushCsvAsync(ConfigId, Csv);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/import/push/csv?configurationId={ConfigId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal("text/csv", request.ContentHeader("Content-Type"));
        Assert.Equal(Encoding.UTF8.GetBytes(Csv), request.BodyBytes);
        Assert.Equal(ImportId, result.ImportId);
    }

    [Fact]
    public async Task PushCsvAsync_Stream_SendsCsvBody()
    {
        var handler = StubHttpHandler.WithJson(ResultJson);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Csv));

        var result = await TestClient.Create(handler).Imports.PushCsvAsync(ConfigId, stream);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/import/push/csv?configurationId={ConfigId}", request.Uri.ToString());
        Assert.Equal("text/csv", request.ContentHeader("Content-Type"));
        Assert.Equal(Encoding.UTF8.GetBytes(Csv), request.BodyBytes);
        Assert.Equal(ImportId, result.ImportId);
    }

    [Fact]
    public async Task PushCsvAsync_Stream_DoesNotDisposeCallerStream()
    {
        var handler = StubHttpHandler.WithJson(ResultJson);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(Csv));

        await TestClient.Create(handler).Imports.PushCsvAsync(ConfigId, stream);

        Assert.True(stream.CanRead);
        Assert.True(stream.CanSeek);
    }

    [Fact]
    public async Task PushCsvAsync_NullArguments_Throw()
    {
        var imports = TestClient.Create(new StubHttpHandler()).Imports;

        await Assert.ThrowsAsync<ArgumentNullException>(() => imports.PushCsvAsync(ConfigId, (string)null!));
        await Assert.ThrowsAsync<ArgumentNullException>(() => imports.PushCsvAsync(ConfigId, (Stream)null!));
    }

    [Fact]
    public async Task PushLookerAsync_SendsPostWithoutBody()
    {
        var handler = StubHttpHandler.WithJson(ResultJson);

        var result = await TestClient.Create(handler).Imports.PushLookerAsync(ConfigId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/import/push/looker?configurationId={ConfigId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Null(request.BodyBytes);
        Assert.Equal(ImportId, result.ImportId);
    }

    [Fact]
    public async Task TriggerAsync_SendsPostWithConfigurationQuery()
    {
        var handler = StubHttpHandler.WithJson(ResultJson);

        var result = await TestClient.Create(handler).Imports.TriggerAsync(ConfigId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/import/trigger?configurationId={ConfigId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal(ImportId, result.ImportId);
    }

    [Fact]
    public async Task GetStatusAsync_Default_OmitsDetailedReportQuery()
    {
        var handler = StubHttpHandler.WithJson(StatusJson("InProgress"));

        var report = await TestClient.Create(handler).Imports.GetStatusAsync(ImportId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/import/{ImportId}/status", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal(ImportStatus.InProgress, report.Status);
        Assert.False(report.IsFinished);
    }

    [Fact]
    public async Task GetStatusAsync_WithDetailedReport_SendsIncludedDetailedReportTrue()
    {
        var handler = StubHttpHandler.WithJson(StatusJson("Completed"));

        await TestClient.Create(handler).Imports.GetStatusAsync(ImportId, includeDetailedReport: true);

        Assert.Equal($"https://pigment.app/api/v1/import/{ImportId}/status?includedDetailedReport=true", handler.Single.Uri.ToString());
    }

    [Fact]
    public async Task GetStatusAsync_MapsStatusErrorsAndDetailedReport()
    {
        var blockId = Guid.NewGuid();
        var scenarioId = Guid.NewGuid();
        var dimensionId = Guid.NewGuid();
        var handler = StubHttpHandler.WithJson($$"""
            {
              "importId":"{{ImportId}}",
              "createdAt":"2024-05-01T10:00:00Z",
              "completedAt":"2024-05-01T10:05:00Z",
              "importStatus":"Failed",
              "errorsDetails":[{"name":"BadRow","description":"Row 3 is invalid"}],
              "detailedReport":{
                "blockType":"Metric",
                "summary":{"insertedCount":5,"updatedCount":4,"deletedCount":3,"skippedCount":2},
                "impactedBlocks":[{
                  "blockId":"{{blockId}}","scenarioId":"{{scenarioId}}",
                  "insertedCount":5,"updatedCount":4,"deletedCount":3,
                  "skippedData":[{"count":2,"reason":"ParsingError","sourceColumnName":"Amount","samples":["abc","x"]}]
                }],
                "autoCreatedDimensionModalities":[{"blockId":"{{dimensionId}}","count":7}]
              }
            }
            """);

        var report = await TestClient.Create(handler).Imports.GetStatusAsync(ImportId, includeDetailedReport: true);

        Assert.Equal(ImportId, report.ImportId);
        Assert.Equal(ImportStatus.Failed, report.Status);
        Assert.True(report.IsFinished);
        Assert.Equal(new DateTimeOffset(2024, 5, 1, 10, 5, 0, TimeSpan.Zero), report.CompletedAt);
        var error = Assert.Single(report.Errors!);
        Assert.Equal("BadRow", error.Name);
        Assert.Equal("Row 3 is invalid", error.Description);

        var detail = report.DetailedReport!;
        Assert.Equal(ImportBlockType.Metric, detail.BlockType);
        Assert.Equal(5, detail.Summary.InsertedCount);
        Assert.Equal(4, detail.Summary.UpdatedCount);
        Assert.Equal(3, detail.Summary.DeletedCount);
        Assert.Equal(2, detail.Summary.SkippedCount);
        var block = Assert.Single(detail.ImpactedBlocks);
        Assert.Equal(blockId, block.BlockId);
        Assert.Equal(scenarioId, block.ScenarioId);
        var skipped = Assert.Single(block.SkippedData);
        Assert.Equal(SkippedDataReason.ParsingError, skipped.Reason);
        Assert.Equal("Amount", skipped.SourceColumnName);
        Assert.Equal(["abc", "x"], skipped.Samples);
        var created = Assert.Single(detail.AutoCreatedDimensionModalities);
        Assert.Equal(dimensionId, created.BlockId);
        Assert.Equal(7, created.Count);
    }

    [Fact]
    public async Task GetStatusAsync_UnknownStatus_MapsToUnknownWithoutThrowing()
    {
        var handler = StubHttpHandler.WithJson(StatusJson("Queued"));

        var report = await TestClient.Create(handler).Imports.GetStatusAsync(ImportId);

        Assert.Equal(ImportStatus.Unknown, report.Status);
    }

    [Fact]
    public async Task GetStatusAsync_UnknownNestedEnums_MapToUnknown()
    {
        var json = $$"""
            {"importId":"{{ImportId}}","createdAt":"2024-05-01T10:00:00Z","importStatus":"Completed","detailedReport":
            """
            + $$"""{"blockType":"Cube","impactedBlocks":[{"blockId":"{{ImportId}}","skippedData":[{"count":1,"reason":"Whatever"}]} ]} }""";
        var handler = StubHttpHandler.WithJson(json);

        var report = await TestClient.Create(handler).Imports.GetStatusAsync(ImportId, true);

        Assert.Equal(ImportBlockType.Unknown, report.DetailedReport!.BlockType);
        Assert.Equal(SkippedDataReason.Unknown, report.DetailedReport.ImpactedBlocks[0].SkippedData[0].Reason);
    }

    [Fact]
    public async Task WaitForCompletionAsync_PollsUntilCompleted_ReturnsLastReport()
    {
        var handler = new StubHttpHandler()
            .EnqueueJson(StatusJson("InProgress"))
            .EnqueueJson(StatusJson("InProgress"))
            .EnqueueJson(StatusJson("Completed"));

        var report = await TestClient.Create(handler).Imports.WaitForCompletionAsync(ImportId, pollingInterval: TimeSpan.FromMilliseconds(1));

        Assert.Equal(3, handler.Requests.Count);
        Assert.All(handler.Requests, r => Assert.Equal($"https://pigment.app/api/v1/import/{ImportId}/status", r.Uri.ToString()));
        Assert.Equal(ImportStatus.Completed, report.Status);
    }

    [Fact]
    public async Task WaitForCompletionAsync_StopsOnFailed()
    {
        var handler = new StubHttpHandler()
            .EnqueueJson(StatusJson("InProgress"))
            .EnqueueJson(StatusJson("Failed"));

        var report = await TestClient.Create(handler).Imports.WaitForCompletionAsync(ImportId, pollingInterval: TimeSpan.FromMilliseconds(1));

        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal(ImportStatus.Failed, report.Status);
    }

    [Fact]
    public async Task WaitForCompletionAsync_WithDetailedReport_SendsFlagOnEveryPoll()
    {
        var handler = new StubHttpHandler()
            .EnqueueJson(StatusJson("InProgress"))
            .EnqueueJson(StatusJson("Completed"));

        await TestClient.Create(handler).Imports.WaitForCompletionAsync(ImportId, includeDetailedReport: true, pollingInterval: TimeSpan.FromMilliseconds(1));

        Assert.All(handler.Requests, r => Assert.EndsWith("?includedDetailedReport=true", r.Uri.ToString()));
    }

    [Fact]
    public async Task WaitForCompletionAsync_UsesOptionsPollingIntervalByDefault()
    {
        var handler = new StubHttpHandler()
            .EnqueueJson(StatusJson("InProgress"))
            .EnqueueJson(StatusJson("Completed"));
        var client = TestClient.Create(handler, o => o.PollingInterval = TimeSpan.FromMilliseconds(1));

        var report = await client.Imports.WaitForCompletionAsync(ImportId);

        Assert.Equal(ImportStatus.Completed, report.Status);
    }

    [Fact]
    public async Task WaitForCompletionAsync_Canceled_Throws()
    {
        var handler = new StubHttpHandler(_ => StubHttpHandler.Json(StatusJson("InProgress")));
        using var cts = new CancellationTokenSource();
        var client = TestClient.Create(handler);

        var task = client.Imports.WaitForCompletionAsync(ImportId, pollingInterval: TimeSpan.FromMilliseconds(1), cancellationToken: cts.Token);
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task);
    }

    [Fact]
    public async Task PushCsvAsync_ServerError_ThrowsPigmentApiException()
    {
        var handler = StubHttpHandler.WithJson("""{"error":"bad"}""", HttpStatusCode.BadRequest);

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Imports.PushCsvAsync(ConfigId, Csv));

        Assert.Equal(HttpStatusCode.BadRequest, ex.StatusCode);
    }
}

using PigmentApp.Api.Models;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class DataFlowsClientTests
{
    private static readonly Guid AppId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid FlowId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid ExecutionId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private static readonly Guid ConfigId = Guid.Parse("44444444-4444-4444-4444-444444444444");

    private static string ExecutionJson(string status) =>
        $$"""{"dataFlowExecutionId":"{{ExecutionId}}","dataFlowId":"{{FlowId}}","status":"{{status}}","createdAt":"2024-05-01T10:00:00Z"}""";

    [Fact]
    public async Task GetDataFlowsAsync_SendsApplicationQueryAndParsesFlows()
    {
        var handler = StubHttpHandler.WithJson($$"""
            [{"dataFlowId":"{{FlowId}}","name":"Nightly","description":"Runs nightly","applicationId":"{{AppId}}",
              "steps":[{"executionOrder":1,"configurationId":"{{ConfigId}}"},{"executionOrder":2}]}]
            """);

        var result = await TestClient.Create(handler).DataFlows.GetDataFlowsAsync(AppId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/dataFlows?applicationId={AppId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        var flow = Assert.Single(result);
        Assert.Equal(FlowId, flow.Id);
        Assert.Equal("Nightly", flow.Name);
        Assert.Equal("Runs nightly", flow.Description);
        Assert.Equal(AppId, flow.ApplicationId);
        Assert.Equal(2, flow.Steps.Count);
        Assert.Equal(1, flow.Steps[0].ExecutionOrder);
        Assert.Equal(ConfigId, flow.Steps[0].ConfigurationId);
        Assert.Null(flow.Steps[1].ConfigurationId);
    }

    [Fact]
    public async Task TriggerAsync_SendsPostWithDataFlowIdQuery()
    {
        var handler = StubHttpHandler.WithJson($$"""{"dataFlowExecutionId":"{{ExecutionId}}"}""");

        var result = await TestClient.Create(handler).DataFlows.TriggerAsync(FlowId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/dataFlow/trigger?dataFlowId={FlowId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Null(request.BodyBytes);
        Assert.Equal(ExecutionId, result.DataFlowExecutionId);
    }

    [Fact]
    public async Task GetStatusAsync_SendsGetAndParsesExecution()
    {
        var importId = Guid.NewGuid();
        var handler = StubHttpHandler.WithJson($$"""
            {"dataFlowExecutionId":"{{ExecutionId}}","dataFlowId":"{{FlowId}}","status":"PartialFailure",
             "createdAt":"2024-05-01T10:00:00Z","completedAt":"2024-05-01T10:10:00Z",
             "steps":[{"executionOrder":1,"status":"Completed","configurationId":"{{ConfigId}}","executionId":"{{importId}}"},
                      {"executionOrder":2,"status":"Skipped"}]}
            """);

        var execution = await TestClient.Create(handler).DataFlows.GetStatusAsync(ExecutionId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/dataFlow/{ExecutionId}/status", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal(ExecutionId, execution.Id);
        Assert.Equal(FlowId, execution.DataFlowId);
        Assert.Equal(DataFlowStatus.PartialFailure, execution.Status);
        Assert.True(execution.IsFinished);
        Assert.Equal(new DateTimeOffset(2024, 5, 1, 10, 10, 0, TimeSpan.Zero), execution.CompletedAt);
        Assert.Equal(DataFlowStepStatus.Completed, execution.Steps[0].Status);
        Assert.Equal(importId, execution.Steps[0].ExecutionId);
        Assert.Equal(DataFlowStepStatus.Skipped, execution.Steps[1].Status);
        Assert.Null(execution.Steps[1].ConfigurationId);
    }

    [Fact]
    public async Task GetStatusAsync_UnknownStatus_MapsToUnknown()
    {
        var handler = StubHttpHandler.WithJson(ExecutionJson("Queued"));

        var execution = await TestClient.Create(handler).DataFlows.GetStatusAsync(ExecutionId);

        Assert.Equal(DataFlowStatus.Unknown, execution.Status);
    }

    [Theory]
    [InlineData("InProgress", false)]
    [InlineData("Completed", true)]
    [InlineData("PartialFailure", true)]
    [InlineData("Failed", true)]
    public async Task GetStatusAsync_IsFinished_ReflectsStatus(string status, bool finished)
    {
        var handler = StubHttpHandler.WithJson(ExecutionJson(status));

        var execution = await TestClient.Create(handler).DataFlows.GetStatusAsync(ExecutionId);

        Assert.Equal(finished, execution.IsFinished);
    }

    [Fact]
    public async Task WaitForCompletionAsync_StopsOnPartialFailure()
    {
        var handler = new StubHttpHandler()
            .EnqueueJson(ExecutionJson("InProgress"))
            .EnqueueJson(ExecutionJson("InProgress"))
            .EnqueueJson(ExecutionJson("PartialFailure"));

        var execution = await TestClient.Create(handler).DataFlows.WaitForCompletionAsync(ExecutionId, TimeSpan.FromMilliseconds(1));

        Assert.Equal(3, handler.Requests.Count);
        Assert.All(handler.Requests, r => Assert.Equal($"https://pigment.app/api/v1/dataFlow/{ExecutionId}/status", r.Uri.ToString()));
        Assert.Equal(DataFlowStatus.PartialFailure, execution.Status);
    }

    [Fact]
    public async Task WaitForCompletionAsync_ReturnsImmediatelyWhenAlreadyCompleted()
    {
        var handler = StubHttpHandler.WithJson(ExecutionJson("Completed"));

        var execution = await TestClient.Create(handler).DataFlows.WaitForCompletionAsync(ExecutionId, TimeSpan.FromMilliseconds(1));

        Assert.Single(handler.Requests);
        Assert.Equal(DataFlowStatus.Completed, execution.Status);
    }

    [Fact]
    public async Task WaitForCompletionAsync_NonPositiveInterval_Throws()
    {
        var handler = StubHttpHandler.WithJson(ExecutionJson("Completed"));

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => TestClient.Create(handler).DataFlows.WaitForCompletionAsync(ExecutionId, TimeSpan.Zero));
    }
}

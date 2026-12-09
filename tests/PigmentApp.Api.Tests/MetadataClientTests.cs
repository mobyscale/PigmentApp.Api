using PigmentApp.Api.Models;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class MetadataClientTests
{
    private static readonly Guid AppId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid BlockId = Guid.Parse("22222222-2222-2222-2222-222222222222");

    [Fact]
    public async Task GetApplicationsAsync_SendsGetAndParsesApplications()
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{AppId}}","name":"Planning"}]""");

        var result = await TestClient.Create(handler).Metadata.GetApplicationsAsync();

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://pigment.app/api/v1/applications", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        var app = Assert.Single(result);
        Assert.Equal(AppId, app.Id);
        Assert.Equal("Planning", app.Name);
    }

    [Fact]
    public async Task GetSnapshotsAsync_ParsesSnapshotsAndEnums()
    {
        var cloneId = Guid.NewGuid();
        var handler = StubHttpHandler.WithJson($$"""
            [{
              "id":"{{BlockId}}","name":"Snap","status":"InProgress","date":"2024-05-01T10:30:00Z",
              "applications":[{"seedApplicationId":"{{AppId}}","cloneApplicationId":"{{cloneId}}","name":"App"}],
              "dependencyApplications":[{"cloneApplicationId":"{{cloneId}}","name":"Dep"}]
            }]
            """);

        var result = await TestClient.Create(handler).Metadata.GetSnapshotsAsync();

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal("https://pigment.app/api/v1/applications/snapshots", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        var snapshot = Assert.Single(result);
        Assert.Equal(ApplicationSnapshotStatus.InProgress, snapshot.Status);
        Assert.Equal(new DateTimeOffset(2024, 5, 1, 10, 30, 0, TimeSpan.Zero), snapshot.Date);
        var app = Assert.Single(snapshot.Applications);
        Assert.Equal(AppId, app.SeedApplicationId);
        Assert.Equal(cloneId, app.CloneApplicationId);
        var dependency = Assert.Single(snapshot.DependencyApplications);
        Assert.Null(dependency.SeedApplicationId);
        Assert.Equal("Dep", dependency.Name);
    }

    [Fact]
    public async Task GetSnapshotsAsync_UnknownStatus_MapsToUnknown()
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{BlockId}}","name":"S","status":"Paused","date":"2024-05-01T00:00:00Z"}]""");

        var result = await TestClient.Create(handler).Metadata.GetSnapshotsAsync();

        Assert.Equal(ApplicationSnapshotStatus.Unknown, Assert.Single(result).Status);
    }

    [Fact]
    public async Task GetBlocksAsync_SendsApplicationQuery()
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{BlockId}}","name":"Sales","type":"Metric"}]""");

        var result = await TestClient.Create(handler).Metadata.GetBlocksAsync(AppId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/blocks?applicationId={AppId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        var block = Assert.Single(result);
        Assert.Equal(BlockType.Metric, block.Type);
        Assert.Equal("Sales", block.Name);
    }

    [Fact]
    public async Task GetBlocksAsync_WithoutApplication_OmitsQuery()
    {
        var handler = StubHttpHandler.WithJson("[]");

        await TestClient.Create(handler).Metadata.GetBlocksAsync();

        Assert.Equal("https://pigment.app/api/v1/blocks", handler.Single.Uri.ToString());
    }

    [Theory]
    [InlineData("DimensionList", BlockType.DimensionList)]
    [InlineData("TransactionList", BlockType.TransactionList)]
    [InlineData("Metric", BlockType.Metric)]
    [InlineData("Table", BlockType.Table)]
    [InlineData("Dashboard", BlockType.Unknown)]
    public async Task GetBlocksAsync_ParsesBlockType(string wire, BlockType expected)
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{BlockId}}","name":"B","type":"{{wire}}"}]""");

        var result = await TestClient.Create(handler).Metadata.GetBlocksAsync();

        Assert.Equal(expected, Assert.Single(result).Type);
    }

    [Fact]
    public async Task GetViewsAsync_SendsApplicationAndBlockQuery()
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{BlockId}}","name":"My view","type":"Personal"}]""");

        var result = await TestClient.Create(handler).Metadata.GetViewsAsync(AppId, BlockId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/views?applicationId={AppId}&blockId={BlockId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal(ViewType.Personal, Assert.Single(result).Type);
    }

    [Fact]
    public async Task GetViewsAsync_OnlyBlock_OmitsApplication()
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{BlockId}}","name":"V","type":"Public"}]""");

        var result = await TestClient.Create(handler).Metadata.GetViewsAsync(blockId: BlockId);

        Assert.Equal($"https://pigment.app/api/v1/views?blockId={BlockId}", handler.Single.Uri.ToString());
        Assert.Equal(ViewType.Public, Assert.Single(result).Type);
    }

    [Fact]
    public async Task GetViewsAsync_NoFilters_OmitsQuery()
    {
        var handler = StubHttpHandler.WithJson("[]");

        await TestClient.Create(handler).Metadata.GetViewsAsync();

        Assert.Equal("https://pigment.app/api/v1/views", handler.Single.Uri.ToString());
    }

    [Fact]
    public async Task GetImportConfigurationsAsync_SendsApplicationAndBlockQuery()
    {
        var handler = StubHttpHandler.WithJson($$"""[{"id":"{{BlockId}}","name":"Nightly load"}]""");

        var result = await TestClient.Create(handler).Metadata.GetImportConfigurationsAsync(AppId, BlockId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/importConfigurations?applicationId={AppId}&blockId={BlockId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        var configuration = Assert.Single(result);
        Assert.Equal(BlockId, configuration.Id);
        Assert.Equal("Nightly load", configuration.Name);
    }

    [Fact]
    public async Task GetImportConfigurationsAsync_NoFilters_OmitsQuery()
    {
        var handler = StubHttpHandler.WithJson("[]");

        await TestClient.Create(handler).Metadata.GetImportConfigurationsAsync();

        Assert.Equal("https://pigment.app/api/v1/importConfigurations", handler.Single.Uri.ToString());
    }
}

using System.Net;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class HttpVersionTests
{
    private static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    private static void AssertHttp2(RecordedRequest request)
    {
        Assert.Equal(HttpVersion.Version20, request.Version);
        Assert.Equal(HttpVersionPolicy.RequestVersionOrHigher, request.VersionPolicy);
    }

    [Fact]
    public async Task Export_UsesHttp2WithoutFallback()
    {
        var handler = new StubHttpHandler(_ => StubHttpHandler.Csv("a,b"));
        var client = TestClient.Create(handler);

        await using var csv = await client.Exports.ExportTableAsync(Id);

        AssertHttp2(handler.Single);
    }

    [Fact]
    public async Task JsonGet_UsesHttp2WithoutFallback()
    {
        var handler = StubHttpHandler.WithJson("[]");
        var client = TestClient.Create(handler);

        await client.Metadata.GetApplicationsAsync();

        AssertHttp2(handler.Single);
    }

    [Fact]
    public async Task Upload_UsesHttp2WithoutFallback()
    {
        var handler = StubHttpHandler.WithJson($$"""{"id":"{{Id}}","applicationId":"{{Id}}","displayFilename":"a.txt","sizeBytes":1}""");
        var client = TestClient.Create(handler);
        using var content = new MemoryStream([1]);

        await client.Files.UploadAsync(Id, content, "a.txt");

        AssertHttp2(handler.Single);
    }
}

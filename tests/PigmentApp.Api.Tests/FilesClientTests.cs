using System.Text;
using PigmentApp.Api.Models;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class FilesClientTests
{
    private static readonly Guid AppId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid FileId = Guid.Parse("55555555-5555-5555-5555-555555555555");
    private static readonly Guid OrgId = Guid.Parse("66666666-6666-6666-6666-666666666666");
    private static readonly Guid UserId = Guid.Parse("77777777-7777-7777-7777-777777777777");

    private static string FileJson(Guid id, string name = "report.pdf") =>
        $$"""{"id":"{{id}}","organizationId":"{{OrgId}}","applicationId":"{{AppId}}","displayFilename":"{{name}}","contentType":"application/pdf","mimeType":"application/pdf","sizeBytes":1234,"uploadedBy":"{{UserId}}","uploadedAt":"2024-05-01T10:00:00Z"}""";

    [Fact]
    public async Task UploadAsync_SendsMultipartWithFilePart()
    {
        var handler = StubHttpHandler.WithJson(FileJson(FileId));
        using var content = new MemoryStream(Encoding.UTF8.GetBytes("hello file"));

        var file = await TestClient.Create(handler).Files.UploadAsync(AppId, content, "report.pdf", "application/pdf");

        var request = handler.Single;
        Assert.Equal(HttpMethod.Post, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/files?applicationId={AppId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.StartsWith("multipart/form-data", request.ContentHeader("Content-Type"));

        var body = request.Body!;
        Assert.Contains("Content-Disposition: form-data; name=file; filename=report.pdf", body);
        Assert.Contains("Content-Type: application/pdf", body);
        Assert.Contains("hello file", body);

        Assert.Equal(FileId, file.Id);
        Assert.Equal(OrgId, file.OrganizationId);
        Assert.Equal(AppId, file.ApplicationId);
        Assert.Equal("report.pdf", file.DisplayFilename);
        Assert.Equal("application/pdf", file.ContentType);
        Assert.Equal("application/pdf", file.MimeType);
        Assert.Equal(1234, file.SizeBytes);
        Assert.Equal(UserId, file.UploadedBy);
        Assert.Equal(new DateTimeOffset(2024, 5, 1, 10, 0, 0, TimeSpan.Zero), file.UploadedAt);
    }

    [Fact]
    public async Task UploadAsync_WithoutContentType_UsesOctetStream()
    {
        var handler = StubHttpHandler.WithJson(FileJson(FileId));
        using var content = new MemoryStream([1, 2, 3]);

        await TestClient.Create(handler).Files.UploadAsync(AppId, content, "data.bin");

        Assert.Contains("Content-Type: application/octet-stream", handler.Single.Body!);
    }

    [Fact]
    public async Task UploadAsync_DoesNotDisposeCallerStream()
    {
        var handler = StubHttpHandler.WithJson(FileJson(FileId));
        using var content = new MemoryStream([1, 2, 3]);

        await TestClient.Create(handler).Files.UploadAsync(AppId, content, "data.bin");

        Assert.True(content.CanRead);
    }

    [Fact]
    public async Task UploadAsync_InvalidArguments_Throw()
    {
        var files = TestClient.Create(new StubHttpHandler()).Files;
        using var content = new MemoryStream();

        await Assert.ThrowsAsync<ArgumentNullException>(() => files.UploadAsync(AppId, null!, "a.txt"));
        await Assert.ThrowsAsync<ArgumentNullException>(() => files.UploadAsync(AppId, content, null!));
        await Assert.ThrowsAsync<ArgumentException>(() => files.UploadAsync(AppId, content, " "));
    }

    [Fact]
    public async Task GetFilesAsync_WithoutCursor_OmitsCursorQuery()
    {
        var handler = StubHttpHandler.WithJson($$"""{"items":[{{FileJson(FileId)}}],"nextCursor":"abc","hasMore":true}""");

        var page = await TestClient.Create(handler).Files.GetFilesAsync(AppId);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/files?applicationId={AppId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal(FileId, Assert.Single(page.Items).Id);
        Assert.Equal("abc", page.NextCursor);
        Assert.True(page.HasMore);
    }

    [Fact]
    public async Task GetFilesAsync_WithCursor_SendsEscapedCursorQuery()
    {
        var handler = StubHttpHandler.WithJson("""{"items":[],"hasMore":false}""");

        var page = await TestClient.Create(handler).Files.GetFilesAsync(AppId, "a b+c/=");

        Assert.Equal($"https://pigment.app/api/v1/files?applicationId={AppId}&cursor=a%20b%2Bc%2F%3D", handler.Single.Uri.AbsoluteUri);
        Assert.Empty(page.Items);
        Assert.Null(page.NextCursor);
        Assert.False(page.HasMore);
    }

    [Fact]
    public async Task GetAllFilesAsync_FollowsNextCursorWhileHasMore()
    {
        var id1 = Guid.NewGuid();
        var id2 = Guid.NewGuid();
        var id3 = Guid.NewGuid();
        var handler = new StubHttpHandler()
            .EnqueueJson($$"""{"items":[{{FileJson(id1)}},{{FileJson(id2)}}],"nextCursor":"page2","hasMore":true}""")
            .EnqueueJson($$"""{"items":[{{FileJson(id3)}}],"nextCursor":"ignored","hasMore":false}""");

        var ids = new List<Guid>();
        await foreach (var file in TestClient.Create(handler).Files.GetAllFilesAsync(AppId))
        {
            ids.Add(file.Id);
        }

        Assert.Equal([id1, id2, id3], ids);
        Assert.Equal(2, handler.Requests.Count);
        Assert.Equal($"https://pigment.app/api/v1/files?applicationId={AppId}", handler.Requests[0].Uri.ToString());
        Assert.Equal($"https://pigment.app/api/v1/files?applicationId={AppId}&cursor=page2", handler.Requests[1].Uri.ToString());
    }

    [Fact]
    public async Task GetAllFilesAsync_HasMoreWithoutCursor_StopsInsteadOfLooping()
    {
        var handler = StubHttpHandler.WithJson($$"""{"items":[{{FileJson(FileId)}}],"hasMore":true}""");

        var count = 0;
        await foreach (var _ in TestClient.Create(handler).Files.GetAllFilesAsync(AppId))
        {
            count++;
        }

        Assert.Equal(1, count);
        Assert.Single(handler.Requests);
    }

    [Fact]
    public async Task DownloadAsync_ReturnsFileBytes()
    {
        byte[] bytes = [0, 1, 2, 3, 250, 255];
        var handler = new StubHttpHandler(_ => StubHttpHandler.Bytes(bytes));

        using var stream = await TestClient.Create(handler).Files.DownloadAsync(AppId, FileId);
        using var buffer = new MemoryStream();
        await stream.CopyToAsync(buffer);

        var request = handler.Single;
        Assert.Equal(HttpMethod.Get, request.Method);
        Assert.Equal($"https://pigment.app/api/v1/files/{FileId}/content?applicationId={AppId}", request.Uri.ToString());
        Assert.Equal("Bearer test-key", request.Header("Authorization"));
        Assert.Equal(bytes, buffer.ToArray());
    }
}

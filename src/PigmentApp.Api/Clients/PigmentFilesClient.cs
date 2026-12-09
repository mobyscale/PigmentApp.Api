using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using PigmentApp.Api.Internal;
using PigmentApp.Api.Models;

namespace PigmentApp.Api;

internal sealed class PigmentFilesClient(PigmentHttp http) : IPigmentFilesClient
{
    private const PigmentApiScope Scope = PigmentApiScope.Files;

    public Task<PigmentFile> UploadAsync(Guid applicationId, Stream content, string fileName, string? contentType = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(fileName);

        var file = new StreamContent(content);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType ?? "application/octet-stream");

        var request = new HttpRequestMessage(HttpMethod.Post, http.BuildUri("api/v1/files", ("applicationId", applicationId.ToString())))
        {
            Content = new MultipartFormDataContent { { file, "file", fileName } },
        };
        return http.SendForJsonAsync(request, Scope, PigmentJsonContext.Default.PigmentFile, cancellationToken);
    }

    public Task<PigmentFilePage> GetFilesAsync(Guid applicationId, string? cursor = null, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri("api/v1/files", ("applicationId", applicationId.ToString()), ("cursor", cursor));
        return http.GetJsonAsync(Scope, uri, PigmentJsonContext.Default.PigmentFilePage, cancellationToken);
    }

    public async IAsyncEnumerable<PigmentFile> GetAllFilesAsync(Guid applicationId, [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        string? cursor = null;
        do
        {
            var page = await GetFilesAsync(applicationId, cursor, cancellationToken).ConfigureAwait(false);
            foreach (var file in page.Items)
            {
                yield return file;
            }

            cursor = page.HasMore ? page.NextCursor : null;
        }
        while (cursor is not null);
    }

    public Task<Stream> DownloadAsync(Guid applicationId, Guid fileId, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri($"api/v1/files/{fileId}/content", ("applicationId", applicationId.ToString()));
        return http.SendForStreamAsync(new HttpRequestMessage(HttpMethod.Get, uri), Scope, cancellationToken);
    }
}

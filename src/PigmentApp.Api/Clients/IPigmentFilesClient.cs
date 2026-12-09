using PigmentApp.Api.Models;

namespace PigmentApp.Api;

/// <summary>
/// The Files API: upload, list and download files in a Pigment application.
/// Requires an API key with the Files scope.
/// </summary>
public interface IPigmentFilesClient
{
    /// <summary>Uploads a file to an application.</summary>
    /// <param name="applicationId">The application ID.</param>
    /// <param name="content">The file content. The client does not dispose the stream.</param>
    /// <param name="fileName">The file name.</param>
    /// <param name="contentType">The content type of the file. The default is <c>application/octet-stream</c>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<PigmentFile> UploadAsync(Guid applicationId, Stream content, string fileName, string? contentType = null, CancellationToken cancellationToken = default);

    /// <summary>Gets one page of the files in an application.</summary>
    /// <param name="applicationId">The application ID.</param>
    /// <param name="cursor">The <see cref="PigmentFilePage.NextCursor"/> of the previous page, or <see langword="null"/> for the first page.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<PigmentFilePage> GetFilesAsync(Guid applicationId, string? cursor = null, CancellationToken cancellationToken = default);

    /// <summary>Gets all files in an application. The client requests more pages as you enumerate.</summary>
    /// <param name="applicationId">The application ID.</param>
    /// <param name="cancellationToken">A token to cancel the requests.</param>
    IAsyncEnumerable<PigmentFile> GetAllFilesAsync(Guid applicationId, CancellationToken cancellationToken = default);

    /// <summary>Downloads the content of a file. Dispose the stream when you are done.</summary>
    /// <param name="applicationId">The application that contains the file.</param>
    /// <param name="fileId">The file ID.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<Stream> DownloadAsync(Guid applicationId, Guid fileId, CancellationToken cancellationToken = default);
}

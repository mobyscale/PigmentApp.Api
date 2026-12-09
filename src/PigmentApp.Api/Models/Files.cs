namespace PigmentApp.Api.Models;

/// <summary>The metadata of a file stored in a Pigment application.</summary>
public sealed record PigmentFile
{
    /// <summary>The file ID.</summary>
    public Guid Id { get; init; }

    /// <summary>The ID of the organization that owns the file.</summary>
    public Guid OrganizationId { get; init; }

    /// <summary>The ID of the application that contains the file.</summary>
    public Guid ApplicationId { get; init; }

    /// <summary>The file name.</summary>
    public string DisplayFilename { get; init; } = string.Empty;

    /// <summary>The content type that was given when the file was uploaded.</summary>
    public string? ContentType { get; init; }

    /// <summary>The MIME type that Pigment detected.</summary>
    public string? MimeType { get; init; }

    /// <summary>The file size in bytes.</summary>
    public long SizeBytes { get; init; }

    /// <summary>The ID of the user that uploaded the file.</summary>
    public Guid UploadedBy { get; init; }

    /// <summary>When the file was uploaded.</summary>
    public DateTimeOffset UploadedAt { get; init; }
}

/// <summary>One page of file metadata.</summary>
public sealed record PigmentFilePage
{
    /// <summary>The files on this page.</summary>
    public IReadOnlyList<PigmentFile> Items { get; init; } = [];

    /// <summary>The cursor for the next page, or <see langword="null"/> when there are no more pages.</summary>
    public string? NextCursor { get; init; }

    /// <summary>Gets a value that indicates whether there are more pages.</summary>
    public bool HasMore { get; init; }
}

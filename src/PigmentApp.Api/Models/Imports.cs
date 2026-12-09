using System.Text.Json.Serialization;
using PigmentApp.Api.Internal;

namespace PigmentApp.Api.Models;

/// <summary>The result of starting an import.</summary>
public sealed record ImportResult
{
    /// <summary>The import ID. Use it to get the import status.</summary>
    public Guid ImportId { get; init; }
}

/// <summary>The status report of an import, list data copy or metric data copy.</summary>
public sealed record ImportReport
{
    /// <summary>The import ID.</summary>
    public Guid ImportId { get; init; }

    /// <summary>When the import started.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the import finished, or <see langword="null"/> while it is in progress.</summary>
    public DateTimeOffset? CompletedAt { get; init; }

    /// <summary>The import status.</summary>
    [JsonPropertyName("importStatus")]
    public ImportStatus Status { get; init; }

    /// <summary>The errors of a failed import.</summary>
    [JsonPropertyName("errorsDetails")]
    public IReadOnlyList<ImportError>? Errors { get; init; }

    /// <summary>The detailed report. Only returned when it is requested.</summary>
    public DetailedImportReport? DetailedReport { get; init; }

    /// <summary>Gets a value that indicates whether the import has finished, with or without success.</summary>
    [JsonIgnore]
    public bool IsFinished => Status is not ImportStatus.InProgress;
}

/// <summary>The status of an import.</summary>
[JsonConverter(typeof(LenientEnumConverter<ImportStatus>))]
public enum ImportStatus
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>The import is in progress.</summary>
    InProgress,

    /// <summary>The import is complete.</summary>
    Completed,

    /// <summary>The import failed.</summary>
    Failed,
}

/// <summary>An import error.</summary>
public sealed record ImportError
{
    /// <summary>The error name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The error description.</summary>
    public string Description { get; init; } = string.Empty;
}

/// <summary>Summary statistics and per-block results of an import.</summary>
public sealed record DetailedImportReport
{
    /// <summary>The type of the target block.</summary>
    public ImportBlockType BlockType { get; init; }

    /// <summary>The totals for the import.</summary>
    public ImportStatistics Summary { get; init; } = new();

    /// <summary>The results for each block that the import changed.</summary>
    public IReadOnlyList<ImportBlockReport> ImpactedBlocks { get; init; } = [];

    /// <summary>The dimension items that the import created automatically.</summary>
    public IReadOnlyList<AutoCreatedDimensionItems> AutoCreatedDimensionModalities { get; init; } = [];
}

/// <summary>The type of block that an import targets.</summary>
[JsonConverter(typeof(LenientEnumConverter<ImportBlockType>))]
public enum ImportBlockType
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>A metric.</summary>
    Metric,

    /// <summary>A list.</summary>
    List,
}

/// <summary>Row counts for an import.</summary>
public sealed record ImportStatistics
{
    /// <summary>The number of inserted rows.</summary>
    public long InsertedCount { get; init; }

    /// <summary>The number of updated rows.</summary>
    public long UpdatedCount { get; init; }

    /// <summary>The number of deleted rows.</summary>
    public long DeletedCount { get; init; }

    /// <summary>The number of skipped rows.</summary>
    public long SkippedCount { get; init; }
}

/// <summary>The import result for one block.</summary>
public sealed record ImportBlockReport
{
    /// <summary>The block ID.</summary>
    public Guid BlockId { get; init; }

    /// <summary>The scenario ID, when the block uses scenarios.</summary>
    public Guid? ScenarioId { get; init; }

    /// <summary>The number of inserted rows.</summary>
    public long InsertedCount { get; init; }

    /// <summary>The number of updated rows.</summary>
    public long UpdatedCount { get; init; }

    /// <summary>The number of deleted rows.</summary>
    public long DeletedCount { get; init; }

    /// <summary>The skipped data, grouped by reason.</summary>
    public IReadOnlyList<SkippedData> SkippedData { get; init; } = [];
}

/// <summary>Data that an import skipped for one reason.</summary>
public sealed record SkippedData
{
    /// <summary>The number of skipped values.</summary>
    public long Count { get; init; }

    /// <summary>Why the data was skipped.</summary>
    public SkippedDataReason Reason { get; init; }

    /// <summary>The source column, when the reason applies to one column.</summary>
    public string? SourceColumnName { get; init; }

    /// <summary>Sample values that were skipped.</summary>
    public IReadOnlyList<string> Samples { get; init; } = [];
}

/// <summary>Why an import skipped data.</summary>
[JsonConverter(typeof(LenientEnumConverter<SkippedDataReason>))]
public enum SkippedDataReason
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>The value could not be parsed.</summary>
    ParsingError,

    /// <summary>The dimension item does not exist, so the default or blank item was used.</summary>
    MissingModalityUseDefaultOrNullModality,

    /// <summary>The dimension item does not exist, so the row was skipped.</summary>
    MissingModalitySkippedDataRow,

    /// <summary>The API key does not have write access to the data.</summary>
    MissingWriteAccessRights,

    /// <summary>The dimension item does not exist in the snapshot.</summary>
    MissingModalitiesFromSnapshot,
}

/// <summary>The number of dimension items that an import created in one dimension list.</summary>
public sealed record AutoCreatedDimensionItems
{
    /// <summary>The ID of the dimension list.</summary>
    public Guid BlockId { get; init; }

    /// <summary>The number of created items.</summary>
    public long Count { get; init; }
}

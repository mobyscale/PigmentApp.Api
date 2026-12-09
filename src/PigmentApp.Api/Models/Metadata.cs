using System.Text.Json.Serialization;
using PigmentApp.Api.Internal;

namespace PigmentApp.Api.Models;

/// <summary>A Pigment application.</summary>
public sealed record Application
{
    /// <summary>The application ID.</summary>
    public Guid Id { get; init; }

    /// <summary>The application name.</summary>
    public string Name { get; init; } = string.Empty;
}

/// <summary>A snapshot of one or more Pigment applications.</summary>
public sealed record ApplicationSnapshot
{
    /// <summary>The snapshot ID.</summary>
    public Guid Id { get; init; }

    /// <summary>The snapshot name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The snapshot status.</summary>
    public ApplicationSnapshotStatus Status { get; init; }

    /// <summary>The date of the snapshot.</summary>
    public DateTimeOffset Date { get; init; }

    /// <summary>The applications included in the snapshot.</summary>
    public IReadOnlyList<SnapshotApplication> Applications { get; init; } = [];

    /// <summary>The dependency applications included in the snapshot.</summary>
    public IReadOnlyList<SnapshotDependencyApplication> DependencyApplications { get; init; } = [];
}

/// <summary>An application included in a snapshot.</summary>
public sealed record SnapshotApplication
{
    /// <summary>The ID of the live (source) application.</summary>
    public Guid SeedApplicationId { get; init; }

    /// <summary>The ID of the snapshot copy of the application, when it exists.</summary>
    public Guid? CloneApplicationId { get; init; }

    /// <summary>The application name.</summary>
    public string Name { get; init; } = string.Empty;
}

/// <summary>A dependency application included in a snapshot.</summary>
public sealed record SnapshotDependencyApplication
{
    /// <summary>The ID of the live (source) application, when it exists.</summary>
    public Guid? SeedApplicationId { get; init; }

    /// <summary>The ID of the snapshot copy of the application.</summary>
    public Guid CloneApplicationId { get; init; }

    /// <summary>The application name.</summary>
    public string? Name { get; init; }
}

/// <summary>The status of an application snapshot.</summary>
[JsonConverter(typeof(LenientEnumConverter<ApplicationSnapshotStatus>))]
public enum ApplicationSnapshotStatus
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>The snapshot is scheduled.</summary>
    Scheduled,

    /// <summary>The snapshot is in progress.</summary>
    InProgress,

    /// <summary>The snapshot is complete.</summary>
    Completed,

    /// <summary>The snapshot failed.</summary>
    Failed,
}

/// <summary>A block (list, metric or table) in a Pigment application.</summary>
public sealed record Block
{
    /// <summary>The block ID.</summary>
    public Guid Id { get; init; }

    /// <summary>The block name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The block type.</summary>
    public BlockType Type { get; init; }
}

/// <summary>The type of a block.</summary>
[JsonConverter(typeof(LenientEnumConverter<BlockType>))]
public enum BlockType
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>A dimension list.</summary>
    DimensionList,

    /// <summary>A transaction list.</summary>
    TransactionList,

    /// <summary>A metric.</summary>
    Metric,

    /// <summary>A table.</summary>
    Table,
}

/// <summary>A saved view on a block.</summary>
public sealed record View
{
    /// <summary>The view ID.</summary>
    public Guid Id { get; init; }

    /// <summary>The view name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The view visibility.</summary>
    public ViewType Type { get; init; }
}

/// <summary>The visibility of a view.</summary>
[JsonConverter(typeof(LenientEnumConverter<ViewType>))]
public enum ViewType
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>A view that all users with access to the block can see.</summary>
    Public,

    /// <summary>A view that only its owner can see.</summary>
    Personal,
}

/// <summary>An import configuration on a block.</summary>
public sealed record ImportConfiguration
{
    /// <summary>The import configuration ID. Use it to push or trigger imports.</summary>
    public Guid Id { get; init; }

    /// <summary>The import configuration name.</summary>
    public string Name { get; init; } = string.Empty;
}

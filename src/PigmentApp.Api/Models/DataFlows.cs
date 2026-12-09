using System.Text.Json.Serialization;
using PigmentApp.Api.Internal;

namespace PigmentApp.Api.Models;

/// <summary>A Data Flow: an ordered set of imports that run together.</summary>
public sealed record DataFlow
{
    /// <summary>The Data Flow ID.</summary>
    [JsonPropertyName("dataFlowId")]
    public Guid Id { get; init; }

    /// <summary>The Data Flow name.</summary>
    public string Name { get; init; } = string.Empty;

    /// <summary>The Data Flow description.</summary>
    public string? Description { get; init; }

    /// <summary>The ID of the application that contains the Data Flow.</summary>
    public Guid ApplicationId { get; init; }

    /// <summary>The steps of the Data Flow.</summary>
    public IReadOnlyList<DataFlowStep> Steps { get; init; } = [];
}

/// <summary>A step of a Data Flow.</summary>
public sealed record DataFlowStep
{
    /// <summary>The position of the step in the execution order.</summary>
    public int ExecutionOrder { get; init; }

    /// <summary>The import configuration that the step runs.</summary>
    public Guid? ConfigurationId { get; init; }
}

/// <summary>The result of triggering a Data Flow.</summary>
public sealed record DataFlowTriggerResult
{
    /// <summary>The execution ID. Use it to get the execution status.</summary>
    public Guid DataFlowExecutionId { get; init; }
}

/// <summary>An execution of a Data Flow.</summary>
public sealed record DataFlowExecution
{
    /// <summary>The execution ID.</summary>
    [JsonPropertyName("dataFlowExecutionId")]
    public Guid Id { get; init; }

    /// <summary>The Data Flow ID.</summary>
    public Guid DataFlowId { get; init; }

    /// <summary>The execution status.</summary>
    public DataFlowStatus Status { get; init; }

    /// <summary>When the execution started.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>When the execution finished, or <see langword="null"/> while it is in progress.</summary>
    public DateTimeOffset? CompletedAt { get; init; }

    /// <summary>The status of each step.</summary>
    public IReadOnlyList<DataFlowExecutionStep> Steps { get; init; } = [];

    /// <summary>Gets a value that indicates whether the execution has finished, with or without success.</summary>
    [JsonIgnore]
    public bool IsFinished => Status is not DataFlowStatus.InProgress;
}

/// <summary>The status of one step in a Data Flow execution.</summary>
public sealed record DataFlowExecutionStep
{
    /// <summary>The position of the step in the execution order.</summary>
    public int ExecutionOrder { get; init; }

    /// <summary>The step status.</summary>
    public DataFlowStepStatus Status { get; init; }

    /// <summary>The import configuration that the step runs.</summary>
    public Guid? ConfigurationId { get; init; }

    /// <summary>The import ID of the step. Use it to get the import report.</summary>
    public Guid? ExecutionId { get; init; }
}

/// <summary>The status of a Data Flow execution.</summary>
[JsonConverter(typeof(LenientEnumConverter<DataFlowStatus>))]
public enum DataFlowStatus
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>The execution is in progress.</summary>
    InProgress,

    /// <summary>All steps completed.</summary>
    Completed,

    /// <summary>Some steps failed.</summary>
    PartialFailure,

    /// <summary>The execution failed.</summary>
    Failed,
}

/// <summary>The status of one step in a Data Flow execution.</summary>
[JsonConverter(typeof(LenientEnumConverter<DataFlowStepStatus>))]
public enum DataFlowStepStatus
{
    /// <summary>A value that this version of the library does not recognize.</summary>
    Unknown = 0,

    /// <summary>The step is in progress.</summary>
    InProgress,

    /// <summary>The step completed.</summary>
    Completed,

    /// <summary>The step failed.</summary>
    Failed,

    /// <summary>The step was skipped.</summary>
    Skipped,
}

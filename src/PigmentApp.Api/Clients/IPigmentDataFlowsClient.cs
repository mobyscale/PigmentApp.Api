using PigmentApp.Api.Models;

namespace PigmentApp.Api;

/// <summary>
/// The Data Flows API: list and trigger Data Flows, and get execution status.
/// Requires an API key with the Data Flows scope.
/// </summary>
public interface IPigmentDataFlowsClient
{
    /// <summary>Gets the Data Flows of an application.</summary>
    /// <param name="applicationId">The application ID.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<IReadOnlyList<DataFlow>> GetDataFlowsAsync(Guid applicationId, CancellationToken cancellationToken = default);

    /// <summary>Starts an execution of a Data Flow.</summary>
    /// <param name="dataFlowId">The Data Flow ID.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The execution ID. Use <see cref="WaitForCompletionAsync"/> to wait for the execution to finish.</returns>
    Task<DataFlowTriggerResult> TriggerAsync(Guid dataFlowId, CancellationToken cancellationToken = default);

    /// <summary>Gets the status of a Data Flow execution.</summary>
    /// <param name="executionId">The execution ID that <see cref="TriggerAsync"/> returned.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<DataFlowExecution> GetStatusAsync(Guid executionId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the execution status at an interval until the execution is no longer in progress.
    /// This method does not throw when the execution fails; examine <see cref="DataFlowExecution.Status"/>.
    /// </summary>
    /// <param name="executionId">The execution ID that <see cref="TriggerAsync"/> returned.</param>
    /// <param name="pollingInterval">The time between requests. The default is <see cref="PigmentOptions.PollingInterval"/>.</param>
    /// <param name="cancellationToken">A token to stop waiting. Use a token with a timeout to limit the wait.</param>
    Task<DataFlowExecution> WaitForCompletionAsync(Guid executionId, TimeSpan? pollingInterval = null, CancellationToken cancellationToken = default);
}

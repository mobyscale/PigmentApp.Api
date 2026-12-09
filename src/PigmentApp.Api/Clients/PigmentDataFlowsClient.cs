using PigmentApp.Api.Internal;
using PigmentApp.Api.Models;

namespace PigmentApp.Api;

internal sealed class PigmentDataFlowsClient(PigmentHttp http) : IPigmentDataFlowsClient
{
    private const PigmentApiScope Scope = PigmentApiScope.DataFlows;

    public async Task<IReadOnlyList<DataFlow>> GetDataFlowsAsync(Guid applicationId, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri("api/v1/dataFlows", ("applicationId", applicationId.ToString()));
        return await http.GetJsonAsync(Scope, uri, PigmentJsonContext.Default.DataFlowArray, cancellationToken).ConfigureAwait(false);
    }

    public Task<DataFlowTriggerResult> TriggerAsync(Guid dataFlowId, CancellationToken cancellationToken = default)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, http.BuildUri("api/v1/dataFlow/trigger", ("dataFlowId", dataFlowId.ToString())));
        return http.SendForJsonAsync(request, Scope, PigmentJsonContext.Default.DataFlowTriggerResult, cancellationToken);
    }

    public Task<DataFlowExecution> GetStatusAsync(Guid executionId, CancellationToken cancellationToken = default) =>
        http.GetJsonAsync(Scope, http.BuildUri($"api/v1/dataFlow/{executionId}/status"), PigmentJsonContext.Default.DataFlowExecution, cancellationToken);

    public Task<DataFlowExecution> WaitForCompletionAsync(Guid executionId, TimeSpan? pollingInterval = null, CancellationToken cancellationToken = default) =>
        Polling.UntilAsync(
            ct => GetStatusAsync(executionId, ct),
            execution => execution.IsFinished,
            pollingInterval ?? http.Options.PollingInterval,
            cancellationToken);
}

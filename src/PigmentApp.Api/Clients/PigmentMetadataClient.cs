using PigmentApp.Api.Internal;
using PigmentApp.Api.Models;

namespace PigmentApp.Api;

internal sealed class PigmentMetadataClient(PigmentHttp http) : IPigmentMetadataClient
{
    private const PigmentApiScope Scope = PigmentApiScope.Metadata;

    public async Task<IReadOnlyList<Application>> GetApplicationsAsync(CancellationToken cancellationToken = default) =>
        await http.GetJsonAsync(Scope, http.BuildUri("api/v1/applications"), PigmentJsonContext.Default.ApplicationArray, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<ApplicationSnapshot>> GetSnapshotsAsync(CancellationToken cancellationToken = default) =>
        await http.GetJsonAsync(Scope, http.BuildUri("api/v1/applications/snapshots"), PigmentJsonContext.Default.ApplicationSnapshotArray, cancellationToken).ConfigureAwait(false);

    public async Task<IReadOnlyList<Block>> GetBlocksAsync(Guid? applicationId = null, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri("api/v1/blocks", ("applicationId", applicationId?.ToString()));
        return await http.GetJsonAsync(Scope, uri, PigmentJsonContext.Default.BlockArray, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<View>> GetViewsAsync(Guid? applicationId = null, Guid? blockId = null, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri("api/v1/views", ("applicationId", applicationId?.ToString()), ("blockId", blockId?.ToString()));
        return await http.GetJsonAsync(Scope, uri, PigmentJsonContext.Default.ViewArray, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<ImportConfiguration>> GetImportConfigurationsAsync(Guid? applicationId = null, Guid? blockId = null, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri("api/v1/importConfigurations", ("applicationId", applicationId?.ToString()), ("blockId", blockId?.ToString()));
        return await http.GetJsonAsync(Scope, uri, PigmentJsonContext.Default.ImportConfigurationArray, cancellationToken).ConfigureAwait(false);
    }
}

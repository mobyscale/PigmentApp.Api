using PigmentApp.Api.Models;

namespace PigmentApp.Api;

/// <summary>
/// The Modeling metadata API: applications, snapshots, blocks, views and import configurations.
/// Requires an API key with the Modeling metadata scope.
/// </summary>
public interface IPigmentMetadataClient
{
    /// <summary>Gets all applications in the workspace.</summary>
    Task<IReadOnlyList<Application>> GetApplicationsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets all application snapshots, including scheduled, in-progress and failed ones.</summary>
    Task<IReadOnlyList<ApplicationSnapshot>> GetSnapshotsAsync(CancellationToken cancellationToken = default);

    /// <summary>Gets the lists, metrics and tables of the workspace or of one application.</summary>
    /// <param name="applicationId">The application to get blocks from, or <see langword="null"/> for all applications.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<IReadOnlyList<Block>> GetBlocksAsync(Guid? applicationId = null, CancellationToken cancellationToken = default);

    /// <summary>Gets the views of a block.</summary>
    /// <param name="applicationId">The application that contains the block.</param>
    /// <param name="blockId">The block to get views from.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<IReadOnlyList<View>> GetViewsAsync(Guid? applicationId = null, Guid? blockId = null, CancellationToken cancellationToken = default);

    /// <summary>Gets the import configurations of a block.</summary>
    /// <param name="applicationId">The application that contains the block.</param>
    /// <param name="blockId">The block to get import configurations from.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<IReadOnlyList<ImportConfiguration>> GetImportConfigurationsAsync(Guid? applicationId = null, Guid? blockId = null, CancellationToken cancellationToken = default);
}

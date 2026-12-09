using PigmentApp.Api.Models;

namespace PigmentApp.Api;

/// <summary>
/// The Import API: push CSV data, trigger integration imports and data copies, and get import status.
/// Requires an API key with the Import scope.
/// </summary>
public interface IPigmentImportsClient
{
    /// <summary>Starts an import of CSV data with an import configuration.</summary>
    /// <param name="configurationId">The import configuration ID.</param>
    /// <param name="csv">The CSV data. The client does not dispose the stream.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The import ID. Use <see cref="WaitForCompletionAsync"/> to wait for the import to finish.</returns>
    Task<ImportResult> PushCsvAsync(Guid configurationId, Stream csv, CancellationToken cancellationToken = default);

    /// <summary>Starts an import of CSV data with an import configuration.</summary>
    /// <param name="configurationId">The import configuration ID.</param>
    /// <param name="csv">The CSV data.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    /// <returns>The import ID. Use <see cref="WaitForCompletionAsync"/> to wait for the import to finish.</returns>
    Task<ImportResult> PushCsvAsync(Guid configurationId, string csv, CancellationToken cancellationToken = default);

    /// <summary>Starts an import of a Looker Look with an import configuration.</summary>
    /// <param name="configurationId">The import configuration ID.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<ImportResult> PushLookerAsync(Guid configurationId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Starts an integration import, list data copy or metric data copy. Pigment detects the type from the configuration.
    /// </summary>
    /// <param name="configurationId">The import configuration ID.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<ImportResult> TriggerAsync(Guid configurationId, CancellationToken cancellationToken = default);

    /// <summary>Gets the status of an import, list data copy or metric data copy.</summary>
    /// <param name="importId">The import ID.</param>
    /// <param name="includeDetailedReport">
    /// <see langword="true"/> to include row counts and per-block results. This makes the request slower.
    /// </param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<ImportReport> GetStatusAsync(Guid importId, bool includeDetailedReport = false, CancellationToken cancellationToken = default);

    /// <summary>
    /// Gets the import status at an interval until the import is no longer in progress.
    /// This method does not throw when the import fails; examine <see cref="ImportReport.Status"/>.
    /// </summary>
    /// <param name="importId">The import ID.</param>
    /// <param name="includeDetailedReport"><see langword="true"/> to include row counts and per-block results.</param>
    /// <param name="pollingInterval">The time between requests. The default is <see cref="PigmentOptions.PollingInterval"/>.</param>
    /// <param name="cancellationToken">A token to stop waiting. Use a token with a timeout to limit the wait.</param>
    Task<ImportReport> WaitForCompletionAsync(Guid importId, bool includeDetailedReport = false, TimeSpan? pollingInterval = null, CancellationToken cancellationToken = default);
}

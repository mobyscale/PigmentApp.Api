using PigmentApp.Api.Models;

namespace PigmentApp.Api;

/// <summary>
/// The Export API: export views, lists, metrics and tables as CSV.
/// Requires an API key with the Export scope.
/// </summary>
/// <remarks>
/// The <c>*Async</c> methods return the CSV as a stream, which is best for large exports. Dispose the stream when you are done.
/// The <c>*AsStringAsync</c> methods read the full CSV into memory.
/// </remarks>
public interface IPigmentExportsClient
{
    /// <summary>Exports the data of a view as CSV.</summary>
    /// <param name="viewId">The view ID.</param>
    /// <param name="fieldDelimiter">The field delimiter. The API uses a semicolon when this is <see langword="null"/>.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<Stream> ExportViewAsync(Guid viewId, ExportCsvDelimiter? fieldDelimiter = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ExportViewAsync"/>
    Task<string> ExportViewAsStringAsync(Guid viewId, ExportCsvDelimiter? fieldDelimiter = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Exports the items of a list as CSV. The first column contains the internal ID of each item; treat it as an opaque value.
    /// </summary>
    /// <param name="listId">The list ID.</param>
    /// <param name="request">The export options, or <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<Stream> ExportListAsync(Guid listId, ListExportRequest? request = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ExportListAsync"/>
    Task<string> ExportListAsStringAsync(Guid listId, ListExportRequest? request = null, CancellationToken cancellationToken = default);

    /// <summary>Exports the data of a metric as CSV.</summary>
    /// <param name="metricId">The metric ID.</param>
    /// <param name="request">The export options, or <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<Stream> ExportMetricAsync(Guid metricId, MetricExportRequest? request = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ExportMetricAsync"/>
    Task<string> ExportMetricAsStringAsync(Guid metricId, MetricExportRequest? request = null, CancellationToken cancellationToken = default);

    /// <summary>Exports the data of a table as CSV.</summary>
    /// <param name="tableId">The table ID.</param>
    /// <param name="request">The export options, or <see langword="null"/> for the defaults.</param>
    /// <param name="cancellationToken">A token to cancel the request.</param>
    Task<Stream> ExportTableAsync(Guid tableId, TableExportRequest? request = null, CancellationToken cancellationToken = default);

    /// <inheritdoc cref="ExportTableAsync"/>
    Task<string> ExportTableAsStringAsync(Guid tableId, TableExportRequest? request = null, CancellationToken cancellationToken = default);
}

using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization.Metadata;
using PigmentApp.Api.Internal;
using PigmentApp.Api.Models;

namespace PigmentApp.Api;

internal sealed class PigmentExportsClient(PigmentHttp http) : IPigmentExportsClient
{
    private const PigmentApiScope Scope = PigmentApiScope.Export;

    private static readonly MediaTypeWithQualityHeaderValue AcceptCsv = new("text/csv");

    public Task<Stream> ExportViewAsync(Guid viewId, ExportCsvDelimiter? fieldDelimiter = null, CancellationToken cancellationToken = default) =>
        http.SendForStreamAsync(CreateViewRequest(viewId, fieldDelimiter), Scope, cancellationToken);

    public Task<string> ExportViewAsStringAsync(Guid viewId, ExportCsvDelimiter? fieldDelimiter = null, CancellationToken cancellationToken = default) =>
        http.SendForStringAsync(CreateViewRequest(viewId, fieldDelimiter), Scope, cancellationToken);

    public Task<Stream> ExportListAsync(Guid listId, ListExportRequest? request = null, CancellationToken cancellationToken = default) =>
        http.SendForStreamAsync(CreateListRequest(listId, request), Scope, cancellationToken);

    public Task<string> ExportListAsStringAsync(Guid listId, ListExportRequest? request = null, CancellationToken cancellationToken = default) =>
        http.SendForStringAsync(CreateListRequest(listId, request), Scope, cancellationToken);

    public Task<Stream> ExportMetricAsync(Guid metricId, MetricExportRequest? request = null, CancellationToken cancellationToken = default) =>
        http.SendForStreamAsync(CreateMetricRequest(metricId, request), Scope, cancellationToken);

    public Task<string> ExportMetricAsStringAsync(Guid metricId, MetricExportRequest? request = null, CancellationToken cancellationToken = default) =>
        http.SendForStringAsync(CreateMetricRequest(metricId, request), Scope, cancellationToken);

    public Task<Stream> ExportTableAsync(Guid tableId, TableExportRequest? request = null, CancellationToken cancellationToken = default) =>
        http.SendForStreamAsync(CreateTableRequest(tableId, request), Scope, cancellationToken);

    public Task<string> ExportTableAsStringAsync(Guid tableId, TableExportRequest? request = null, CancellationToken cancellationToken = default) =>
        http.SendForStringAsync(CreateTableRequest(tableId, request), Scope, cancellationToken);

    private HttpRequestMessage CreateViewRequest(Guid viewId, ExportCsvDelimiter? fieldDelimiter)
    {
        var uri = http.BuildUri($"api/v1/export/view/{viewId}", ("fieldDelimiter", fieldDelimiter?.ToString()));
        return CreateRequest(HttpMethod.Get, uri, content: null);
    }

    private HttpRequestMessage CreateListRequest(Guid listId, ListExportRequest? request) =>
        CreatePostRequest($"api/v1/export/list/{listId}", request ?? new(), PigmentJsonContext.Default.ListExportRequest);

    private HttpRequestMessage CreateMetricRequest(Guid metricId, MetricExportRequest? request) =>
        CreatePostRequest($"api/v1/export/metric/{metricId}", request ?? new(), PigmentJsonContext.Default.MetricExportRequest);

    private HttpRequestMessage CreateTableRequest(Guid tableId, TableExportRequest? request) =>
        CreatePostRequest($"api/v1/export/table/{tableId}", request ?? new(), PigmentJsonContext.Default.TableExportRequest);

    private HttpRequestMessage CreatePostRequest<T>(string path, T body, JsonTypeInfo<T> typeInfo) =>
        CreateRequest(HttpMethod.Post, http.BuildUri(path), JsonContent.Create(body, typeInfo));

    private static HttpRequestMessage CreateRequest(HttpMethod method, Uri uri, HttpContent? content)
    {
        var request = new HttpRequestMessage(method, uri) { Content = content };
        request.Headers.Accept.Add(AcceptCsv);
        return request;
    }
}

using System.Net.Http.Headers;
using System.Text;
using PigmentApp.Api.Internal;
using PigmentApp.Api.Models;

namespace PigmentApp.Api;

internal sealed class PigmentImportsClient(PigmentHttp http) : IPigmentImportsClient
{
    private const PigmentApiScope Scope = PigmentApiScope.Import;

    public Task<ImportResult> PushCsvAsync(Guid configurationId, Stream csv, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csv);
        return PushCsvAsync(configurationId, new StreamContent(csv), cancellationToken);
    }

    public Task<ImportResult> PushCsvAsync(Guid configurationId, string csv, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(csv);
        return PushCsvAsync(configurationId, new ByteArrayContent(Encoding.UTF8.GetBytes(csv)), cancellationToken);
    }

    public Task<ImportResult> PushLookerAsync(Guid configurationId, CancellationToken cancellationToken = default) =>
        PostAsync("api/v1/import/push/looker", configurationId, content: null, cancellationToken);

    public Task<ImportResult> TriggerAsync(Guid configurationId, CancellationToken cancellationToken = default) =>
        PostAsync("api/v1/import/trigger", configurationId, content: null, cancellationToken);

    public Task<ImportReport> GetStatusAsync(Guid importId, bool includeDetailedReport = false, CancellationToken cancellationToken = default)
    {
        var uri = http.BuildUri(
            $"api/v1/import/{importId}/status",
            ("includedDetailedReport", includeDetailedReport ? "true" : null));
        return http.GetJsonAsync(Scope, uri, PigmentJsonContext.Default.ImportReport, cancellationToken);
    }

    public Task<ImportReport> WaitForCompletionAsync(Guid importId, bool includeDetailedReport = false, TimeSpan? pollingInterval = null, CancellationToken cancellationToken = default) =>
        Polling.UntilAsync(
            ct => GetStatusAsync(importId, includeDetailedReport, ct),
            report => report.IsFinished,
            pollingInterval ?? http.Options.PollingInterval,
            cancellationToken);

    private Task<ImportResult> PushCsvAsync(Guid configurationId, HttpContent content, CancellationToken cancellationToken)
    {
        content.Headers.ContentType = new MediaTypeHeaderValue("text/csv");
        return PostAsync("api/v1/import/push/csv", configurationId, content, cancellationToken);
    }

    private Task<ImportResult> PostAsync(string path, Guid configurationId, HttpContent? content, CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, http.BuildUri(path, ("configurationId", configurationId.ToString())))
        {
            Content = content,
        };
        return http.SendForJsonAsync(request, Scope, PigmentJsonContext.Default.ImportResult, cancellationToken);
    }
}

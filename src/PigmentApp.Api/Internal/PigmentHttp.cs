using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace PigmentApp.Api.Internal;

/// <summary>Sends requests to the Pigment API with the API key of the correct scope and maps errors.</summary>
internal sealed class PigmentHttp
{
    private static readonly ProductInfoHeaderValue UserAgent =
        new("PigmentApp.Api", typeof(PigmentHttp).Assembly.GetName().Version?.ToString(3));

    private static readonly MediaTypeWithQualityHeaderValue AcceptJson = new("application/json");

    private readonly HttpClient _httpClient;
    private readonly Uri _baseAddress;

    public PigmentHttp(HttpClient httpClient, PigmentOptions options)
    {
        _httpClient = httpClient;
        Options = options;

        // Without a trailing slash, a relative URI replaces the last path segment of the base address.
        var baseAddress = options.BaseAddress.ToString();
        _baseAddress = new Uri(baseAddress.EndsWith('/') ? baseAddress : baseAddress + "/");
    }

    public PigmentOptions Options { get; }

    public Uri BuildUri(string relativePath, params (string Name, string? Value)[] query)
    {
        var builder = new StringBuilder(relativePath);
        var separator = '?';
        foreach (var (name, value) in query)
        {
            if (value is null)
            {
                continue;
            }

            builder.Append(separator).Append(name).Append('=').Append(Uri.EscapeDataString(value));
            separator = '&';
        }

        return new Uri(_baseAddress, builder.ToString());
    }

    public Task<T> GetJsonAsync<T>(PigmentApiScope scope, Uri uri, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken) =>
        SendForJsonAsync(new HttpRequestMessage(HttpMethod.Get, uri), scope, typeInfo, cancellationToken);

    public async Task<T> SendForJsonAsync<T>(HttpRequestMessage request, PigmentApiScope scope, JsonTypeInfo<T> typeInfo, CancellationToken cancellationToken)
    {
        request.Headers.Accept.Add(AcceptJson);
        using var response = await SendAsync(request, scope, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        return await response.Content.ReadFromJsonAsync(typeInfo, cancellationToken).ConfigureAwait(false)
            ?? throw new JsonException($"The Pigment API returned an empty response for {request.Method} {request.RequestUri}.");
    }

    public async Task<Stream> SendForStreamAsync(HttpRequestMessage request, PigmentApiScope scope, CancellationToken cancellationToken)
    {
        var response = await SendAsync(request, scope, HttpCompletionOption.ResponseHeadersRead, cancellationToken).ConfigureAwait(false);
        try
        {
            var stream = await response.Content.ReadAsStreamAsync(cancellationToken).ConfigureAwait(false);
            return new ResponseStream(stream, response);
        }
        catch
        {
            response.Dispose();
            throw;
        }
    }

    public async Task<string> SendForStringAsync(HttpRequestMessage request, PigmentApiScope scope, CancellationToken cancellationToken)
    {
        using var response = await SendAsync(request, scope, HttpCompletionOption.ResponseContentRead, cancellationToken).ConfigureAwait(false);
        return await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
    }

    // The request is not disposed here: that would also dispose a caller-owned upload stream.
    private async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        PigmentApiScope scope,
        HttpCompletionOption completionOption,
        CancellationToken cancellationToken)
    {
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", Options.GetApiKey(scope));
        request.Headers.UserAgent.Add(UserAgent);

        // On HTTP/1.x, Pigment can end a streamed export early with no error, which looks like a complete CSV.
        // RequestVersionOrHigher fails instead of silently falling back to HTTP/1.1.
        request.Version = HttpVersion.Version20;
        request.VersionPolicy = HttpVersionPolicy.RequestVersionOrHigher;

        var response = await _httpClient.SendAsync(request, completionOption, cancellationToken).ConfigureAwait(false);
        if (response.IsSuccessStatusCode)
        {
            return response;
        }

        using (response)
        {
            var body = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            throw new PigmentApiException(response.StatusCode, body, GetRetryAfter(response));
        }
    }

    private static TimeSpan? GetRetryAfter(HttpResponseMessage response) => response.Headers.RetryAfter switch
    {
        { Delta: { } delta } => delta,
        { Date: { } date } => date - DateTimeOffset.UtcNow is var wait && wait > TimeSpan.Zero ? wait : TimeSpan.Zero,
        _ => null,
    };
}

using System.Net;
using System.Text;

namespace PigmentApp.Api.Tests.TestHelpers;

internal sealed record RecordedRequest(
    HttpMethod Method,
    Uri Uri,
    IReadOnlyDictionary<string, string> Headers,
    IReadOnlyDictionary<string, string> ContentHeaders,
    byte[]? BodyBytes,
    Version Version,
    HttpVersionPolicy VersionPolicy)
{
    public string? Body => BodyBytes is null ? null : Encoding.UTF8.GetString(BodyBytes);

    public string? Header(string name) => Headers.TryGetValue(name, out var value) ? value : null;

    public string? ContentHeader(string name) => ContentHeaders.TryGetValue(name, out var value) ? value : null;
}

internal sealed class StubHttpHandler : HttpMessageHandler
{
    private readonly Queue<Func<HttpRequestMessage, HttpResponseMessage>> _queue = new();
    private readonly Func<HttpRequestMessage, HttpResponseMessage>? _fallback;

    public StubHttpHandler()
    {
    }

    public StubHttpHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) => _fallback = respond;

    public List<RecordedRequest> Requests { get; } = [];

    public RecordedRequest Single => Assert.Single(Requests);

    public StubHttpHandler Enqueue(HttpResponseMessage response)
    {
        _queue.Enqueue(_ => response);
        return this;
    }

    public StubHttpHandler EnqueueJson(string json, HttpStatusCode code = HttpStatusCode.OK) => Enqueue(Json(json, code));

    public static StubHttpHandler WithJson(string json, HttpStatusCode code = HttpStatusCode.OK) =>
        new StubHttpHandler().EnqueueJson(json, code);

    public static HttpResponseMessage Json(string json, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    public static HttpResponseMessage Csv(string csv, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new StringContent(csv, Encoding.UTF8, "text/csv") };

    public static HttpResponseMessage Bytes(byte[] bytes, HttpStatusCode code = HttpStatusCode.OK) =>
        new(code) { Content = new ByteArrayContent(bytes) };

    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        byte[]? body = null;
        if (request.Content is not null)
        {
            body = await request.Content.ReadAsByteArrayAsync(cancellationToken);
        }

        Requests.Add(new RecordedRequest(
            request.Method,
            request.RequestUri!,
            request.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value), StringComparer.OrdinalIgnoreCase),
            request.Content?.Headers.ToDictionary(h => h.Key, h => string.Join(", ", h.Value), StringComparer.OrdinalIgnoreCase)
                ?? new Dictionary<string, string>(),
            body,
            request.Version,
            request.VersionPolicy));

        if (_queue.Count > 0)
        {
            return _queue.Dequeue()(request);
        }

        return _fallback is not null
            ? _fallback(request)
            : throw new InvalidOperationException($"No stubbed response for {request.Method} {request.RequestUri}.");
    }
}

internal static class TestClient
{
    public const string Key = "test-key";

    public static PigmentClient Create(StubHttpHandler handler, Action<PigmentOptions>? configure = null)
    {
        var options = new PigmentOptions { ApiKey = Key };
        configure?.Invoke(options);
        return new PigmentClient(new HttpClient(handler), options);
    }
}

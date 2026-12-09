using System.Net;

namespace PigmentApp.Api;

/// <summary>
/// The exception that is thrown when the Pigment API returns an unsuccessful status code.
/// </summary>
public sealed class PigmentApiException : HttpRequestException
{
    /// <summary>Initializes a new instance of the <see cref="PigmentApiException"/> class.</summary>
    public PigmentApiException(HttpStatusCode statusCode, string? responseBody, TimeSpan? retryAfter = null)
        : base(CreateMessage(statusCode, responseBody), inner: null, statusCode)
    {
        ResponseBody = responseBody;
        RetryAfter = retryAfter;
    }

    /// <summary>The response body, which usually describes the error.</summary>
    public string? ResponseBody { get; }

    /// <summary>
    /// The time to wait before the next request, from the <c>Retry-After</c> header of a
    /// <c>429 Too Many Requests</c> response.
    /// </summary>
    public TimeSpan? RetryAfter { get; }

    private static string CreateMessage(HttpStatusCode statusCode, string? responseBody)
    {
        var message = $"The Pigment API returned {(int)statusCode} ({statusCode}).";
        return string.IsNullOrWhiteSpace(responseBody) ? message : $"{message} {responseBody}";
    }
}

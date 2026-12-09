using System.Net;
using System.Net.Http.Headers;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class ErrorHandlingTests
{
    [Fact]
    public async Task NonSuccessResponse_ThrowsPigmentApiExceptionWithStatusAndBody()
    {
        var handler = StubHttpHandler.WithJson("""{"message":"bad key"}""", HttpStatusCode.Unauthorized);

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Metadata.GetApplicationsAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, ex.StatusCode);
        Assert.Equal("""{"message":"bad key"}""", ex.ResponseBody);
        Assert.Null(ex.RetryAfter);
        Assert.Contains("401", ex.Message);
        Assert.Contains("bad key", ex.Message);
    }

    [Fact]
    public async Task PigmentApiException_IsHttpRequestException()
    {
        var handler = StubHttpHandler.WithJson("{}", HttpStatusCode.InternalServerError);

        var ex = await Assert.ThrowsAnyAsync<HttpRequestException>(() => TestClient.Create(handler).Metadata.GetApplicationsAsync());

        var api = Assert.IsType<PigmentApiException>(ex);
        Assert.Equal(HttpStatusCode.InternalServerError, api.StatusCode);
    }

    [Fact]
    public async Task TooManyRequests_ExposesRetryAfterSeconds()
    {
        var response = StubHttpHandler.Json("""{"message":"slow down"}""", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(TimeSpan.FromSeconds(30));
        var handler = new StubHttpHandler().Enqueue(response);

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Metadata.GetApplicationsAsync());

        Assert.Equal(HttpStatusCode.TooManyRequests, ex.StatusCode);
        Assert.Equal(TimeSpan.FromSeconds(30), ex.RetryAfter);
    }

    [Fact]
    public async Task TooManyRequests_RetryAfterDateInThePast_IsZero()
    {
        var response = StubHttpHandler.Json("{}", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddMinutes(-5));
        var handler = new StubHttpHandler().Enqueue(response);

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Metadata.GetApplicationsAsync());

        Assert.Equal(TimeSpan.Zero, ex.RetryAfter);
    }

    [Fact]
    public async Task TooManyRequests_RetryAfterDateInTheFuture_IsPositive()
    {
        var response = StubHttpHandler.Json("{}", HttpStatusCode.TooManyRequests);
        response.Headers.RetryAfter = new RetryConditionHeaderValue(DateTimeOffset.UtcNow.AddMinutes(5));
        var handler = new StubHttpHandler().Enqueue(response);

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Metadata.GetApplicationsAsync());

        Assert.InRange(ex.RetryAfter!.Value, TimeSpan.FromMinutes(4), TimeSpan.FromMinutes(5));
    }

    [Fact]
    public async Task StreamExport_NonSuccess_ThrowsPigmentApiException()
    {
        var handler = StubHttpHandler.WithJson("""{"message":"missing"}""", HttpStatusCode.NotFound);

        var ex = await Assert.ThrowsAsync<PigmentApiException>(() => TestClient.Create(handler).Exports.ExportViewAsync(Guid.NewGuid()));

        Assert.Equal(HttpStatusCode.NotFound, ex.StatusCode);
        Assert.Equal("""{"message":"missing"}""", ex.ResponseBody);
    }

    [Fact]
    public async Task EmptyJsonBody_ThrowsJsonException()
    {
        var handler = StubHttpHandler.WithJson("null");

        await Assert.ThrowsAsync<System.Text.Json.JsonException>(() => TestClient.Create(handler).Metadata.GetApplicationsAsync());
    }

    [Fact]
    public async Task CustomBaseAddressWithPathAndNoTrailingSlash_KeepsPath()
    {
        var handler = StubHttpHandler.WithJson("[]");
        var client = TestClient.Create(handler, o => o.BaseAddress = new Uri("https://proxy.example.com/pigment"));

        await client.Metadata.GetApplicationsAsync();

        Assert.Equal("https://proxy.example.com/pigment/api/v1/applications", handler.Single.Uri.ToString());
    }

    [Fact]
    public async Task CustomBaseAddressWithTrailingSlash_KeepsPath()
    {
        var handler = StubHttpHandler.WithJson("[]");
        var client = TestClient.Create(handler, o => o.BaseAddress = new Uri("https://proxy.example.com/pigment/"));

        await client.Metadata.GetBlocksAsync(Guid.Empty);

        Assert.Equal($"https://proxy.example.com/pigment/api/v1/blocks?applicationId={Guid.Empty}", handler.Single.Uri.ToString());
    }

    [Fact]
    public async Task UserAgent_StartsWithPigmentAppApi()
    {
        var handler = StubHttpHandler.WithJson("[]");

        await TestClient.Create(handler).Metadata.GetApplicationsAsync();

        Assert.StartsWith("PigmentApp.Api", handler.Single.Header("User-Agent"));
    }

    [Fact]
    public async Task JsonRequests_SendAcceptApplicationJson()
    {
        var handler = StubHttpHandler.WithJson("[]");

        await TestClient.Create(handler).Metadata.GetApplicationsAsync();

        Assert.Equal("application/json", handler.Single.Header("Accept"));
    }

    [Fact]
    public async Task Cancellation_IsObserved()
    {
        var handler = StubHttpHandler.WithJson("[]");
        using var cts = new CancellationTokenSource();
        await cts.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => TestClient.Create(handler).Metadata.GetApplicationsAsync(cts.Token));
    }
}

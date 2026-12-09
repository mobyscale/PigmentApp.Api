using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class ApiKeyScopeTests
{
    private static readonly Guid Id = Guid.Parse("11111111-1111-1111-1111-111111111111");

    public enum Api
    {
        Import,
        Export,
        Metadata,
        Files,
        DataFlows,
    }

    public static TheoryData<Api> AllApis => new() { Api.Import, Api.Export, Api.Metadata, Api.Files, Api.DataFlows };

    private static void SetScopedKey(PigmentOptions options, Api api, string? key)
    {
        switch (api)
        {
            case Api.Import: options.ImportApiKey = key; break;
            case Api.Export: options.ExportApiKey = key; break;
            case Api.Metadata: options.MetadataApiKey = key; break;
            case Api.Files: options.FilesApiKey = key; break;
            case Api.DataFlows: options.DataFlowsApiKey = key; break;
        }
    }

    private static Task CallAsync(PigmentClient client, Api api) => api switch
    {
        Api.Import => client.Imports.TriggerAsync(Id),
        Api.Export => client.Exports.ExportViewAsStringAsync(Id),
        Api.Metadata => client.Metadata.GetApplicationsAsync(),
        Api.Files => client.Files.GetFilesAsync(Id),
        Api.DataFlows => client.DataFlows.GetDataFlowsAsync(Id),
        _ => throw new ArgumentOutOfRangeException(nameof(api)),
    };

    private static StubHttpHandler HandlerFor(Api api) => api switch
    {
        Api.Import => StubHttpHandler.WithJson($$"""{"importId":"{{Id}}"}"""),
        Api.Export => new StubHttpHandler(_ => StubHttpHandler.Csv("a,b")),
        Api.Metadata => StubHttpHandler.WithJson("[]"),
        Api.Files => StubHttpHandler.WithJson("""{"items":[],"hasMore":false}"""),
        Api.DataFlows => StubHttpHandler.WithJson("[]"),
        _ => throw new ArgumentOutOfRangeException(nameof(api)),
    };

    private static PigmentClient CreateClient(StubHttpHandler handler, Action<PigmentOptions> configure) =>
        new(new HttpClient(handler), Configure(configure));

    private static PigmentOptions Configure(Action<PigmentOptions> configure)
    {
        var options = new PigmentOptions();
        configure(options);
        return options;
    }

    [Theory]
    [MemberData(nameof(AllApis))]
    public async Task ScopedKey_IsUsedForItsApiAndOverridesApiKey(Api api)
    {
        var handler = HandlerFor(api);
        var client = CreateClient(handler, o =>
        {
            o.ApiKey = "fallback";
            SetScopedKey(o, api, "scoped");
        });

        await CallAsync(client, api);

        Assert.Equal("Bearer scoped", handler.Single.Header("Authorization"));
    }

    [Theory]
    [MemberData(nameof(AllApis))]
    public async Task ApiKey_IsFallbackWhenNoScopedKey(Api api)
    {
        var handler = HandlerFor(api);
        var client = CreateClient(handler, o => o.ApiKey = "fallback");

        await CallAsync(client, api);

        Assert.Equal("Bearer fallback", handler.Single.Header("Authorization"));
    }

    [Theory]
    [MemberData(nameof(AllApis))]
    public async Task BlankScopedKey_FallsBackToApiKey(Api api)
    {
        var handler = HandlerFor(api);
        var client = CreateClient(handler, o =>
        {
            o.ApiKey = "fallback";
            SetScopedKey(o, api, "  ");
        });

        await CallAsync(client, api);

        Assert.Equal("Bearer fallback", handler.Single.Header("Authorization"));
    }

    [Theory]
    [MemberData(nameof(AllApis))]
    public async Task OnlyOtherApisScopedKey_ThrowsBeforeSendingRequest(Api api)
    {
        var other = api == Api.Import ? Api.Export : Api.Import;
        var handler = HandlerFor(api);
        var client = CreateClient(handler, o => SetScopedKey(o, other, "other-key"));

        await Assert.ThrowsAsync<InvalidOperationException>(() => CallAsync(client, api));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task ScopedKeys_AreUsedPerApiOnSameClient()
    {
        var handler = new StubHttpHandler(request => request.RequestUri!.AbsolutePath.Contains("export", StringComparison.Ordinal)
            ? StubHttpHandler.Csv("a")
            : StubHttpHandler.Json("[]"));
        var client = CreateClient(handler, o =>
        {
            o.ExportApiKey = "export-key";
            o.MetadataApiKey = "metadata-key";
        });

        await client.Metadata.GetApplicationsAsync();
        await client.Exports.ExportViewAsStringAsync(Id);

        Assert.Equal("Bearer metadata-key", handler.Requests[0].Header("Authorization"));
        Assert.Equal("Bearer export-key", handler.Requests[1].Header("Authorization"));
    }

    [Theory]
    [MemberData(nameof(AllApis))]
    public async Task NoKeyConfigured_ThrowsBeforeSendingRequest(Api api)
    {
        var handler = HandlerFor(api);
        var client = CreateClient(handler, _ => { });

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() => CallAsync(client, api));

        Assert.Contains("ApiKey", ex.Message, StringComparison.Ordinal);
        Assert.Empty(handler.Requests);
    }

    [Theory]
    [MemberData(nameof(AllApis))]
    public async Task OnlyWhitespaceKeys_ThrowsBeforeSendingRequest(Api api)
    {
        var handler = HandlerFor(api);
        var client = CreateClient(handler, o =>
        {
            o.ApiKey = " ";
            SetScopedKey(o, api, "");
        });

        await Assert.ThrowsAsync<InvalidOperationException>(() => CallAsync(client, api));

        Assert.Empty(handler.Requests);
    }

    [Fact]
    public void Constructor_NoKeyConfigured_Succeeds()
    {
        var client = new PigmentClient(new HttpClient(new StubHttpHandler()), new PigmentOptions());

        Assert.NotNull(client.Exports);
    }

    [Fact]
    public void Constructor_OnlyScopedKey_Succeeds()
    {
        var client = new PigmentClient(new HttpClient(new StubHttpHandler()), new PigmentOptions { FilesApiKey = "k" });

        Assert.NotNull(client.Files);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Constructor_NonPositivePollingInterval_ThrowsArgumentException(int seconds)
    {
        var options = new PigmentOptions { ApiKey = "k", PollingInterval = TimeSpan.FromSeconds(seconds) };

        Assert.Throws<ArgumentException>(() => new PigmentClient(new HttpClient(new StubHttpHandler()), options));
    }

    [Fact]
    public void Constructor_RelativeBaseAddress_ThrowsArgumentException()
    {
        var options = new PigmentOptions { ApiKey = "k", BaseAddress = new Uri("/relative", UriKind.Relative) };

        Assert.Throws<ArgumentException>(() => new PigmentClient(new HttpClient(new StubHttpHandler()), options));
    }

    [Fact]
    public void Constructor_NullArguments_Throw()
    {
        Assert.Throws<ArgumentNullException>(() => new PigmentClient(null!, new PigmentOptions { ApiKey = "k" }));
        Assert.Throws<ArgumentNullException>(() => new PigmentClient(new HttpClient(), null!));
    }
}

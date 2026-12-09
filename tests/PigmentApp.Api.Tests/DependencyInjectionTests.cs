using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using PigmentApp.Api.Tests.TestHelpers;

namespace PigmentApp.Api.Tests;

public class DependencyInjectionTests
{
    private static IConfiguration BuildConfiguration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Pigment:ApiKey"] = "config-key",
            ["Pigment:ExportApiKey"] = "config-export-key",
            ["Pigment:BaseAddress"] = "https://proxy.example.com/pigment",
            ["Pigment:PollingInterval"] = "00:00:10",
        })
        .Build();

    private static void AssertAllClientsResolve(IServiceProvider provider)
    {
        Assert.NotNull(provider.GetRequiredService<IPigmentClient>());
        Assert.NotNull(provider.GetRequiredService<IPigmentMetadataClient>());
        Assert.NotNull(provider.GetRequiredService<IPigmentImportsClient>());
        Assert.NotNull(provider.GetRequiredService<IPigmentExportsClient>());
        Assert.NotNull(provider.GetRequiredService<IPigmentDataFlowsClient>());
        Assert.NotNull(provider.GetRequiredService<IPigmentFilesClient>());
    }

    [Fact]
    public void AddPigment_ApiKey_ResolvesAllClients()
    {
        var services = new ServiceCollection();
        services.AddPigment("key");

        using var provider = services.BuildServiceProvider();

        AssertAllClientsResolve(provider);
        Assert.Equal("key", provider.GetRequiredService<IOptions<PigmentOptions>>().Value.ApiKey);
    }

    [Fact]
    public void AddPigment_BlankApiKey_Throws()
    {
        Assert.Throws<ArgumentException>(() => new ServiceCollection().AddPigment(" "));
    }

    [Fact]
    public void AddPigment_Delegate_ResolvesAllClientsAndAppliesOptions()
    {
        var services = new ServiceCollection();
        services.AddPigment(o =>
        {
            o.ApiKey = "key";
            o.PollingInterval = TimeSpan.FromSeconds(2);
        });

        using var provider = services.BuildServiceProvider();

        AssertAllClientsResolve(provider);
        Assert.Equal(TimeSpan.FromSeconds(2), provider.GetRequiredService<IOptions<PigmentOptions>>().Value.PollingInterval);
    }

    [Fact]
    public void AddPigment_ConfigurationSection_BindsOptions()
    {
        var services = new ServiceCollection();
        services.AddPigment(BuildConfiguration().GetSection("Pigment"));

        using var provider = services.BuildServiceProvider();

        AssertAllClientsResolve(provider);
        var options = provider.GetRequiredService<IOptions<PigmentOptions>>().Value;
        Assert.Equal("config-key", options.ApiKey);
        Assert.Equal("config-export-key", options.ExportApiKey);
        Assert.Null(options.ImportApiKey);
        Assert.Equal(new Uri("https://proxy.example.com/pigment"), options.BaseAddress);
        Assert.Equal(TimeSpan.FromSeconds(10), options.PollingInterval);
    }

    [Fact]
    public void AddPigment_ConfigurationSectionWithConfigure_ConfigureOverridesBoundValues()
    {
        var services = new ServiceCollection();
        services.AddPigment(BuildConfiguration().GetSection("Pigment"), o => o.ApiKey = "override");

        using var provider = services.BuildServiceProvider();

        var options = provider.GetRequiredService<IOptions<PigmentOptions>>().Value;
        Assert.Equal("override", options.ApiKey);
        Assert.Equal("config-export-key", options.ExportApiKey);
    }

    [Fact]
    public void HostApplicationBuilder_AddPigment_ResolvesAllClientsFromConfiguration()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddConfiguration(BuildConfiguration());
        builder.AddPigment();

        using var host = builder.Build();

        AssertAllClientsResolve(host.Services);
        var options = host.Services.GetRequiredService<IOptions<PigmentOptions>>().Value;
        Assert.Equal("config-key", options.ApiKey);
        Assert.Equal(TimeSpan.FromSeconds(10), options.PollingInterval);
    }

    [Fact]
    public void HostApplicationBuilder_AddPigment_CustomSectionAndConfigure()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?> { ["Custom:ApiKey"] = "custom" });
        builder.AddPigment("Custom", o => o.PollingInterval = TimeSpan.FromSeconds(3));

        using var host = builder.Build();

        var options = host.Services.GetRequiredService<IOptions<PigmentOptions>>().Value;
        Assert.Equal("custom", options.ApiKey);
        Assert.Equal(TimeSpan.FromSeconds(3), options.PollingInterval);
    }

    [Fact]
    public async Task AddPigment_PrimaryHandlerFromBuilder_ResolvedClientSendsThroughIt()
    {
        var handler = StubHttpHandler.WithJson("""[{"id":"11111111-1111-1111-1111-111111111111","name":"Planning"}]""");
        var services = new ServiceCollection();
        services.AddPigment("di-key").ConfigurePrimaryHttpMessageHandler(() => handler);

        await using var provider = services.BuildServiceProvider();
        var applications = await provider.GetRequiredService<IPigmentMetadataClient>().GetApplicationsAsync();

        var request = handler.Single;
        Assert.Equal("https://pigment.app/api/v1/applications", request.Uri.ToString());
        Assert.Equal("Bearer di-key", request.Header("Authorization"));
        Assert.Equal("Planning", Assert.Single(applications).Name);
    }

    [Fact]
    public async Task AddPigment_ConfiguredBaseAddress_IsUsedForRequests()
    {
        var handler = StubHttpHandler.WithJson("[]");
        var services = new ServiceCollection();
        services.AddPigment(BuildConfiguration().GetSection("Pigment")).ConfigurePrimaryHttpMessageHandler(() => handler);

        await using var provider = services.BuildServiceProvider();
        await provider.GetRequiredService<IPigmentClient>().Metadata.GetApplicationsAsync();

        Assert.Equal("https://proxy.example.com/pigment/api/v1/applications", handler.Single.Uri.ToString());
    }

    [Fact]
    public async Task AddPigment_NoKeyConfigured_HostStartsAndClientsResolve()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddPigment(_ => { });
        using var host = builder.Build();

        await host.StartAsync();

        AssertAllClientsResolve(host.Services);
        await host.StopAsync();
    }

    [Fact]
    public async Task HostApplicationBuilder_AddPigment_NoConfiguration_HostStartsAndClientsResolve()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.AddPigment();
        using var host = builder.Build();

        await host.StartAsync();

        AssertAllClientsResolve(host.Services);
        await host.StopAsync();
    }

    [Fact]
    public async Task AddPigment_NoKeyConfigured_RequestThrowsBeforeSending()
    {
        var handler = StubHttpHandler.WithJson("[]");
        var services = new ServiceCollection();
        services.AddPigment(_ => { }).ConfigurePrimaryHttpMessageHandler(() => handler);

        await using var provider = services.BuildServiceProvider();
        var metadata = provider.GetRequiredService<IPigmentMetadataClient>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => metadata.GetApplicationsAsync());
        Assert.Empty(handler.Requests);
    }

    [Fact]
    public async Task AddPigment_InvalidPollingInterval_HostStartThrows()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddPigment(o =>
        {
            o.ApiKey = "key";
            o.PollingInterval = TimeSpan.Zero;
        });
        using var host = builder.Build();

        var ex = await Assert.ThrowsAsync<OptionsValidationException>(() => host.StartAsync());

        Assert.Contains(ex.Failures, f => f.Contains("PollingInterval", StringComparison.Ordinal));
    }

    [Fact]
    public async Task AddPigment_ValidOptions_HostStartSucceeds()
    {
        var builder = Host.CreateApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
        builder.Services.AddPigment("key");
        using var host = builder.Build();

        await host.StartAsync();
        await host.StopAsync();
    }
}

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using PigmentApp.Api;

namespace Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Extension methods that register the Pigment API client in an <see cref="IServiceCollection"/>.
/// </summary>
public static class PigmentServiceCollectionExtensions
{
    /// <summary>
    /// Registers <see cref="IPigmentClient"/> and the API-specific clients with one API key for all APIs.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="apiKey">The Pigment API key.</param>
    /// <returns>The builder of the underlying <see cref="HttpClient"/>, to add handlers such as a resilience pipeline.</returns>
    public static IHttpClientBuilder AddPigment(this IServiceCollection services, string apiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        return services.AddPigment(options => options.ApiKey = apiKey);
    }

    /// <summary>
    /// Registers <see cref="IPigmentClient"/> and the API-specific clients, configured with a delegate.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">A delegate that configures the <see cref="PigmentOptions"/>.</param>
    /// <returns>The builder of the underlying <see cref="HttpClient"/>, to add handlers such as a resilience pipeline.</returns>
    public static IHttpClientBuilder AddPigment(this IServiceCollection services, Action<PigmentOptions> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        services.Configure(configure);
        return services.AddPigmentCore();
    }

    /// <summary>
    /// Registers <see cref="IPigmentClient"/> and the API-specific clients, bound to a configuration section.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The configuration section to bind, for example <c>configuration.GetSection("Pigment")</c>.</param>
    /// <param name="configure">An optional delegate that changes the <see cref="PigmentOptions"/> after binding.</param>
    /// <returns>The builder of the underlying <see cref="HttpClient"/>, to add handlers such as a resilience pipeline.</returns>
    public static IHttpClientBuilder AddPigment(this IServiceCollection services, IConfiguration configuration, Action<PigmentOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.Configure<PigmentOptions>(configuration);
        if (configure is not null)
        {
            services.Configure(configure);
        }

        return services.AddPigmentCore();
    }

    private static IHttpClientBuilder AddPigmentCore(this IServiceCollection services)
    {
        services.AddOptions<PigmentOptions>().ValidateOnStart();
        services.TryAddEnumerable(ServiceDescriptor.Singleton<IValidateOptions<PigmentOptions>, PigmentOptionsValidator>());

        services.TryAddTransient(sp => sp.GetRequiredService<IPigmentClient>().Metadata);
        services.TryAddTransient(sp => sp.GetRequiredService<IPigmentClient>().Imports);
        services.TryAddTransient(sp => sp.GetRequiredService<IPigmentClient>().Exports);
        services.TryAddTransient(sp => sp.GetRequiredService<IPigmentClient>().DataFlows);
        services.TryAddTransient(sp => sp.GetRequiredService<IPigmentClient>().Files);

        return services
            .AddHttpClient(PigmentClient.HttpClientName)
            .AddTypedClient<IPigmentClient>((httpClient, sp) =>
                new PigmentClient(httpClient, sp.GetRequiredService<IOptions<PigmentOptions>>().Value));
    }
}

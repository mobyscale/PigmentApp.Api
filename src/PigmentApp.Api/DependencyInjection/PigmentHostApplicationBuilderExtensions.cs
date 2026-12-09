using Microsoft.Extensions.DependencyInjection;
using PigmentApp.Api;

namespace Microsoft.Extensions.Hosting;

/// <summary>
/// Extension methods that register the Pigment API client in an <see cref="IHostApplicationBuilder"/>.
/// </summary>
public static class PigmentHostApplicationBuilderExtensions
{
    /// <summary>
    /// Registers <see cref="IPigmentClient"/> and the API-specific clients, bound to the
    /// <c>Pigment</c> configuration section (or <paramref name="sectionName"/>).
    /// </summary>
    /// <param name="builder">The host application builder.</param>
    /// <param name="sectionName">The configuration section name. The default is <c>Pigment</c>.</param>
    /// <param name="configure">An optional delegate that changes the <see cref="PigmentOptions"/> after binding.</param>
    /// <returns>The builder of the underlying <see cref="HttpClient"/>, to add handlers such as a resilience pipeline.</returns>
    public static IHttpClientBuilder AddPigment(
        this IHostApplicationBuilder builder,
        string sectionName = PigmentOptions.DefaultSectionName,
        Action<PigmentOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);
        ArgumentException.ThrowIfNullOrWhiteSpace(sectionName);

        return builder.Services.AddPigment(builder.Configuration.GetSection(sectionName), configure);
    }
}

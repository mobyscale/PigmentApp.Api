using PigmentApp.Api.Internal;

namespace PigmentApp.Api;

/// <summary>A client for the Pigment External API.</summary>
public interface IPigmentClient
{
    /// <summary>The Modeling metadata API: applications, snapshots, blocks, views and import configurations.</summary>
    IPigmentMetadataClient Metadata { get; }

    /// <summary>The Import API.</summary>
    IPigmentImportsClient Imports { get; }

    /// <summary>The Export API.</summary>
    IPigmentExportsClient Exports { get; }

    /// <summary>The Data Flows API.</summary>
    IPigmentDataFlowsClient DataFlows { get; }

    /// <summary>The Files API.</summary>
    IPigmentFilesClient Files { get; }
}

/// <summary>
/// A client for the Pigment External API.
/// </summary>
/// <remarks>
/// In an application that uses dependency injection, register the client with <c>services.AddPigment(...)</c>
/// and inject <see cref="IPigmentClient"/> or one of the API-specific interfaces.
/// </remarks>
public sealed class PigmentClient : IPigmentClient
{
    internal const string HttpClientName = "PigmentApp.Api";

    /// <summary>Initializes a new instance of the <see cref="PigmentClient"/> class.</summary>
    /// <remarks>
    /// The client does not require an API key when it is created. A request throws
    /// <see cref="InvalidOperationException"/> if no key is configured for its API.
    /// </remarks>
    /// <param name="httpClient">The HTTP client to send requests with. The client does not dispose it.</param>
    /// <param name="options">The client settings.</param>
    /// <exception cref="ArgumentException"><see cref="PigmentOptions.BaseAddress"/> or <see cref="PigmentOptions.PollingInterval"/> is not valid.</exception>
    public PigmentClient(HttpClient httpClient, PigmentOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);

        var validation = new PigmentOptionsValidator().Validate(name: null, options);
        if (validation.Failed)
        {
            throw new ArgumentException(validation.FailureMessage, nameof(options));
        }

        var http = new PigmentHttp(httpClient, options);
        Metadata = new PigmentMetadataClient(http);
        Imports = new PigmentImportsClient(http);
        Exports = new PigmentExportsClient(http);
        DataFlows = new PigmentDataFlowsClient(http);
        Files = new PigmentFilesClient(http);
    }

    /// <inheritdoc/>
    public IPigmentMetadataClient Metadata { get; }

    /// <inheritdoc/>
    public IPigmentImportsClient Imports { get; }

    /// <inheritdoc/>
    public IPigmentExportsClient Exports { get; }

    /// <inheritdoc/>
    public IPigmentDataFlowsClient DataFlows { get; }

    /// <inheritdoc/>
    public IPigmentFilesClient Files { get; }
}

namespace PigmentApp.Api;

/// <summary>
/// Settings for the Pigment API client.
/// </summary>
/// <remarks>
/// Pigment API keys are scoped to one API type. Set <see cref="ApiKey"/> to use one key for all requests,
/// or set the scoped keys (for example <see cref="ImportApiKey"/>) to use a different key for each API.
/// A scoped key takes precedence over <see cref="ApiKey"/>.
/// The keys are checked when a request is sent, not at startup: a request for an API with no key throws
/// <see cref="InvalidOperationException"/> before it is sent.
/// </remarks>
public sealed class PigmentOptions
{
    /// <summary>The default configuration section name: <c>Pigment</c>.</summary>
    public const string DefaultSectionName = "Pigment";

    /// <summary>The base address of the Pigment API. The default is <c>https://pigment.app/</c>.</summary>
    public Uri BaseAddress { get; set; } = new("https://pigment.app/");

    /// <summary>The API key to use for an API that does not have a scoped key.</summary>
    public string? ApiKey { get; set; }

    /// <summary>The API key for the Import API (push, trigger and status of imports).</summary>
    public string? ImportApiKey { get; set; }

    /// <summary>The API key for the Export API (view, list, metric and table exports).</summary>
    public string? ExportApiKey { get; set; }

    /// <summary>
    /// The API key for the Modeling metadata API (applications, snapshots, blocks, views and import configurations).
    /// </summary>
    public string? MetadataApiKey { get; set; }

    /// <summary>The API key for the Files API.</summary>
    public string? FilesApiKey { get; set; }

    /// <summary>The API key for the Data Flows API.</summary>
    public string? DataFlowsApiKey { get; set; }

    /// <summary>
    /// The time between status requests when the client waits for an import or Data Flow to finish.
    /// The default is 5 seconds.
    /// </summary>
    public TimeSpan PollingInterval { get; set; } = TimeSpan.FromSeconds(5);

    internal string GetApiKey(PigmentApiScope scope)
    {
        var scopedKey = scope switch
        {
            PigmentApiScope.Import => ImportApiKey,
            PigmentApiScope.Export => ExportApiKey,
            PigmentApiScope.Metadata => MetadataApiKey,
            PigmentApiScope.Files => FilesApiKey,
            PigmentApiScope.DataFlows => DataFlowsApiKey,
            _ => throw new ArgumentOutOfRangeException(nameof(scope), scope, null),
        };

        var key = string.IsNullOrWhiteSpace(scopedKey) ? ApiKey : scopedKey;
        return string.IsNullOrWhiteSpace(key)
            ? throw new InvalidOperationException(
                $"No Pigment API key is configured for the {scope} API. Set {nameof(PigmentOptions)}.{scope}ApiKey or {nameof(PigmentOptions)}.{nameof(ApiKey)}.")
            : key;
    }
}

internal enum PigmentApiScope
{
    Import,
    Export,
    Metadata,
    Files,
    DataFlows,
}

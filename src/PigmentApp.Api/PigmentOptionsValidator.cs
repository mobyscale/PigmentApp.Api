using Microsoft.Extensions.Options;

namespace PigmentApp.Api;

internal sealed class PigmentOptionsValidator : IValidateOptions<PigmentOptions>
{
    public ValidateOptionsResult Validate(string? name, PigmentOptions options)
    {
        List<string>? failures = null;

        if (options.BaseAddress is not { IsAbsoluteUri: true })
        {
            (failures ??= []).Add($"{nameof(PigmentOptions.BaseAddress)} must be an absolute URI.");
        }

        string?[] keys = [options.ApiKey, options.ImportApiKey, options.ExportApiKey, options.MetadataApiKey, options.FilesApiKey, options.DataFlowsApiKey];
        if (keys.All(string.IsNullOrWhiteSpace))
        {
            (failures ??= []).Add($"Set {nameof(PigmentOptions.ApiKey)} or one or more scoped API keys.");
        }

        if (options.PollingInterval <= TimeSpan.Zero)
        {
            (failures ??= []).Add($"{nameof(PigmentOptions.PollingInterval)} must be greater than zero.");
        }

        return failures is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

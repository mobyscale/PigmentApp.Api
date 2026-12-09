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

        // API keys are not validated here. PigmentOptions.GetApiKey checks them when a request is sent,
        // so an app can start without a key and turn off its Pigment features.
        if (options.PollingInterval <= TimeSpan.Zero)
        {
            (failures ??= []).Add($"{nameof(PigmentOptions.PollingInterval)} must be greater than zero.");
        }

        return failures is null ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}

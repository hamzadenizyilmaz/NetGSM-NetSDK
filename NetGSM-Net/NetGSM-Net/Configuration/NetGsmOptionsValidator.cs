using Microsoft.Extensions.Options;

namespace NetGSM.Sdk.Configuration;

public sealed class NetGsmOptionsValidator : IValidateOptions<NetGsmOptions>
{
    public ValidateOptionsResult Validate(string? name, NetGsmOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);

        var failures = new List<string>();

        if (!Enum.IsDefined(options.Environment))
        {
            failures.Add("NetGsm:Environment must be either Sandbox or Production.");
        }

        if (options.Resilience is null)
        {
            failures.Add("NetGsm:Resilience cannot be null.");
        }
        else
        {
            if (options.Resilience.RequestTimeout <= TimeSpan.Zero || options.Resilience.RequestTimeout > TimeSpan.FromMinutes(5))
            {
                failures.Add("NetGsm:Resilience:RequestTimeout must be between 1 millisecond and 5 minutes.");
            }

            if (options.Resilience.MaxRetries < 0 || options.Resilience.MaxRetries > 10)
            {
                failures.Add("NetGsm:Resilience:MaxRetries must be between 0 and 10.");
            }

            if (options.Resilience.BaseRetryDelay <= TimeSpan.Zero || options.Resilience.MaxRetryDelay < options.Resilience.BaseRetryDelay)
            {
                failures.Add("NetGsm:Resilience retry delays must be positive and MaxRetryDelay >= BaseRetryDelay.");
            }

            if (options.Resilience.CircuitBreakerFailureThreshold < 1)
            {
                failures.Add("NetGsm:Resilience:CircuitBreakerFailureThreshold must be >= 1.");
            }

            if (options.Resilience.CircuitBreakerBreakDuration <= TimeSpan.Zero)
            {
                failures.Add("NetGsm:Resilience:CircuitBreakerBreakDuration must be positive.");
            }

            if (options.Resilience.MaxRequestsPerMinute < 1)
            {
                failures.Add("NetGsm:Resilience:MaxRequestsPerMinute must be >= 1.");
            }

            if (options.Resilience.MaxResponseBodyBytes < 1024)
            {
                failures.Add("NetGsm:Resilience:MaxResponseBodyBytes must be >= 1024 bytes.");
            }
        }

        ValidateOptionalUri(options.AuthBaseUrl, nameof(options.AuthBaseUrl), failures);
        ValidateOptionalUri(options.SmsV3BaseUrl, nameof(options.SmsV3BaseUrl), failures);
        ValidateOptionalUri(options.LegacyApiBaseUrl, nameof(options.LegacyApiBaseUrl), failures);
        ValidateOptionalUri(options.IysBaseUrl, nameof(options.IysBaseUrl), failures);
        ValidateOptionalUri(options.WhatsAppBaseUrl, nameof(options.WhatsAppBaseUrl), failures);
        ValidateOptionalUri(options.NetsippBaseUrl, nameof(options.NetsippBaseUrl), failures);
        ValidateOptionalUri(options.LegacyNetsantralBaseUrl, nameof(options.LegacyNetsantralBaseUrl), failures);

        if (options.TokenRefreshSkew < TimeSpan.Zero)
        {
            failures.Add("NetGsm:TokenRefreshSkew cannot be negative.");
        }

        return failures.Count > 0
            ? ValidateOptionsResult.Fail(failures)
            : ValidateOptionsResult.Success;
    }

    private static void ValidateOptionalUri(string? value, string fieldName, List<string> failures)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            failures.Add($"NetGsm:{fieldName} must be an absolute HTTP or HTTPS URI.");
        }
    }
}

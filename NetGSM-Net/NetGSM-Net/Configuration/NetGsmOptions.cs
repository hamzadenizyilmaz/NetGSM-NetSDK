namespace NetGSM.Sdk.Configuration;

public enum NetGsmEnvironment
{
    Sandbox = 0,

    Production = 1
}

public sealed class NetGsmResilienceOptions
{
    public TimeSpan RequestTimeout { get; set; } = TimeSpan.FromSeconds(30);

    public int MaxRetries { get; set; } = 3;

    public TimeSpan BaseRetryDelay { get; set; } = TimeSpan.FromMilliseconds(250);

    public TimeSpan MaxRetryDelay { get; set; } = TimeSpan.FromSeconds(10);

    public int CircuitBreakerFailureThreshold { get; set; } = 5;

    public TimeSpan CircuitBreakerBreakDuration { get; set; } = TimeSpan.FromSeconds(30);

    public int MaxRequestsPerMinute { get; set; } = 600;

    public long MaxResponseBodyBytes { get; set; } = 10 * 1024 * 1024;
}

public sealed class NetGsmOptions
{
    public const string SectionName = "NetGsm";

    public NetGsmEnvironment Environment { get; set; } = NetGsmEnvironment.Sandbox;

    public bool AllowProductionOperations { get; set; }

    public string? ApiKey { get; set; }

    public string? Username { get; set; }

    public string? Password { get; set; }

    public string Scope { get; set; } = "sms";

    public string? DefaultSender { get; set; }

    public string? NetsippApiKey { get; set; }

    public string? NetsantralTenant { get; set; }

    public int? DefaultIysBrandCode { get; set; }

    public string? AuthBaseUrl { get; set; }

    public string? SmsV3BaseUrl { get; set; }

    public string? LegacyApiBaseUrl { get; set; }

    public string? IysBaseUrl { get; set; }

    public string? WhatsAppBaseUrl { get; set; }

    public string? NetsippBaseUrl { get; set; }

    public string? LegacyNetsantralBaseUrl { get; set; }

    public TimeSpan TokenRefreshSkew { get; set; } = TimeSpan.FromMinutes(5);

    public bool UseEnterpriseOtpClient { get; set; }

    public NetGsmResilienceOptions Resilience { get; set; } = new();

    public Uri ResolveAuthBaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(AuthBaseUrl)
            ? AuthBaseUrl
            : Environment == NetGsmEnvironment.Sandbox
                ? "https://ext-sandbox.netgsm.com.tr/auth/v3/"
                : "https://ext-api.netgsm.com.tr/auth/v3/");

    public Uri ResolveSmsV3BaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(SmsV3BaseUrl)
            ? SmsV3BaseUrl
            : Environment == NetGsmEnvironment.Sandbox
                ? "https://ext-sandbox.netgsm.com.tr/sms/v3/"
                : "https://ext-api.netgsm.com.tr/sms/v3/");

    public Uri ResolveLegacyApiBaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(LegacyApiBaseUrl)
            ? LegacyApiBaseUrl
            : "https://api.netgsm.com.tr/");

    public Uri ResolveIysBaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(IysBaseUrl)
            ? IysBaseUrl
            : "https://ext-api.netgsm.com.tr/iys/v1/");

    public Uri ResolveWhatsAppBaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(WhatsAppBaseUrl)
            ? WhatsAppBaseUrl
            : "https://whatsappapi.netgsm.com.tr/v1/netgsm/whatsapp/");

    public Uri ResolveNetsippBaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(NetsippBaseUrl)
            ? NetsippBaseUrl
            : "https://api.netsipp.com/v1/");

    public Uri ResolveLegacyNetsantralBaseUri() => EnsureTrailingSlash(
        !string.IsNullOrWhiteSpace(LegacyNetsantralBaseUrl)
            ? LegacyNetsantralBaseUrl
            : "https://crmsntrl.netgsm.com.tr/");

    private static Uri EnsureTrailingSlash(string raw)
    {
        var normalized = raw.Trim();
        if (!normalized.EndsWith('/'))
        {
            normalized += "/";
        }

        return new Uri(normalized, UriKind.Absolute);
    }
}

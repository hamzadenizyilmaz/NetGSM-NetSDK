using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Webhooks;

public sealed class SmsWebhookRegistrationRequest
{
    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;

    [JsonPropertyName("headers")]
    public string? Headers { get; init; }
}

public sealed class SmsWebhookRegistrationResponse
{
    [JsonPropertyName("url")]
    public string Url { get; init; } = string.Empty;

    [JsonPropertyName("headers")]
    public string? Headers { get; init; }
}

public interface IWebhookClient
{
    Task<SmsWebhookRegistrationResponse> RegisterSmsReportWebhookAsync(SmsWebhookRegistrationRequest request, bool resolveDns = true, CancellationToken cancellationToken = default);

    Task DeleteSmsReportWebhookAsync(CancellationToken cancellationToken = default);

    Task<SmsWebhookRegistrationResponse> RegisterSmsInboxWebhookAsync(SmsWebhookRegistrationRequest request, bool resolveDns = true, CancellationToken cancellationToken = default);

    Task DeleteSmsInboxWebhookAsync(CancellationToken cancellationToken = default);

    bool VerifyCustomWebhookHeader(string? receivedHeaderValue, string expectedHeaderValue);
}

public sealed class WebhookClient : IWebhookClient
{
    private readonly NetGsmHttpExecutor _http;
    private readonly IAuthenticationClient _auth;
    private readonly NetGsmOptions _options;

    public WebhookClient(NetGsmHttpExecutor http, IAuthenticationClient auth, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public Task<SmsWebhookRegistrationResponse> RegisterSmsReportWebhookAsync(SmsWebhookRegistrationRequest request, bool resolveDns = true, CancellationToken cancellationToken = default)
        => RegisterInternalAsync("webhooks/report", request, resolveDns, cancellationToken);

    public Task DeleteSmsReportWebhookAsync(CancellationToken cancellationToken = default)
        => DeleteInternalAsync("webhooks/report", cancellationToken);

    public Task<SmsWebhookRegistrationResponse> RegisterSmsInboxWebhookAsync(SmsWebhookRegistrationRequest request, bool resolveDns = true, CancellationToken cancellationToken = default)
        => RegisterInternalAsync("webhooks/inbox", request, resolveDns, cancellationToken);

    public Task DeleteSmsInboxWebhookAsync(CancellationToken cancellationToken = default)
        => DeleteInternalAsync("webhooks/inbox", cancellationToken);

    public bool VerifyCustomWebhookHeader(string? receivedHeaderValue, string expectedHeaderValue)
    {
        if (string.IsNullOrWhiteSpace(receivedHeaderValue) || string.IsNullOrWhiteSpace(expectedHeaderValue))
        {
            return false;
        }

        var receivedBytes = Encoding.UTF8.GetBytes(receivedHeaderValue.Trim());
        var expectedBytes = Encoding.UTF8.GetBytes(expectedHeaderValue.Trim());
        return receivedBytes.Length == expectedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(receivedBytes, expectedBytes);
    }

    private async Task<SmsWebhookRegistrationResponse> RegisterInternalAsync(
        string endpointPath,
        SmsWebhookRegistrationRequest request,
        bool resolveDns,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        var validatedUri = await WebhookUrlValidator.ValidateAsync(request.Url, resolveDns, requireHttps: false, cancellationToken);
        var validatedHeader = WebhookUrlValidator.ValidateCustomHeader(request.Headers);

        var payload = new SmsWebhookRegistrationRequest
        {
            Url = validatedUri.ToString(),
            Headers = validatedHeader
        };

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), endpointPath);
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = _http.CreateJsonContent(payload) }),
            service: "SMS",
            apiVersion: "V3",
            endpointName: endpointPath,
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

        return _http.DeserializeJson<SmsWebhookRegistrationResponse>(raw);
    }

    private async Task DeleteInternalAsync(string endpointPath, CancellationToken cancellationToken)
    {
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), endpointPath);
        await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Delete, uri)),
            service: "SMS",
            apiVersion: "V3",
            endpointName: endpointPath,
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);
    }
}

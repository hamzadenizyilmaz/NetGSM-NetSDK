using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Balance;

public sealed class BalanceItem
{
    [JsonPropertyName("amount")]
    [JsonConverter(typeof(FlexibleDecimalJsonConverter))]
    public decimal Amount { get; init; }

    [JsonPropertyName("balance_name")]
    public string BalanceName { get; init; } = string.Empty;
}

public sealed class BalanceResponse
{
    [JsonPropertyName("balance")]
    public List<BalanceItem> Balance { get; init; } = [];
}

public interface IBalanceClient
{
    Task<BalanceResponse> GetBalanceAsync(int stip = 3, string? service = null, CancellationToken cancellationToken = default);
}

public sealed class BalanceClient : IBalanceClient
{
    private static readonly HashSet<string> AllowedServices = new(StringComparer.OrdinalIgnoreCase)
    {
        "sms", "otp", "ses", "fax", "whatsapp", "santral", "netsipp", "gsm", "internet", "numara", "ai", "ucret"
    };

    private readonly NetGsmHttpExecutor _http;
    private readonly IAuthenticationClient _auth;
    private readonly NetGsmOptions _options;

    public BalanceClient(NetGsmHttpExecutor http, IAuthenticationClient auth, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public async Task<BalanceResponse> GetBalanceAsync(int stip = 3, string? service = null, CancellationToken cancellationToken = default)
    {
        if (stip is < 1 or > 3)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Balance stip parameter must be 1, 2, or 3.");
        }

        var qs = $"stip={stip}";
        if (!string.IsNullOrWhiteSpace(service))
        {
            var trimmed = service.Trim().ToLowerInvariant();
            if (!AllowedServices.Contains(trimmed))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Unsupported balance service filter '{service}'.");
            }

            qs += $"&service={Uri.EscapeDataString(trimmed)}";
        }

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), $"balance?{qs}");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Get, uri)),
            service: "SMS",
            apiVersion: "V3",
            endpointName: "balance",
            safetyClass: EndpointSafetyClass.SafeRead,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

        return _http.DeserializeJson<BalanceResponse>(raw);
    }
}

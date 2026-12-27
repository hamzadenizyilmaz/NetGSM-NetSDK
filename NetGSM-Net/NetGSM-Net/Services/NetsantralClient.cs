using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Netsantral;

public sealed class OriginateCallRequest
{
    [JsonPropertyName("extension")]
    public string Extension { get; init; } = string.Empty;

    [JsonPropertyName("called")]
    public string Called { get; init; } = string.Empty;

    [JsonPropertyName("ring_timeout")]
    public int RingTimeout { get; init; } = 30;
}

public sealed class LinkupCallRequest
{
    [JsonPropertyName("extension")]
    public string Extension { get; init; } = string.Empty;

    [JsonPropertyName("called")]
    public string Called { get; init; } = string.Empty;

    [JsonPropertyName("warning_file")]
    public string? WarningFile { get; init; }

    [JsonPropertyName("warning_remaining_second")]
    public int? WarningRemainingSecond { get; init; }
}

public sealed class QueueMemberRequest
{
    [JsonPropertyName("queue")]
    public string Queue { get; init; } = string.Empty;

    [JsonPropertyName("extension")]
    public string Extension { get; init; } = string.Empty;
}

public sealed class RedirectCallRequest
{
    [JsonPropertyName("unique_id")]
    public string UniqueId { get; init; } = string.Empty;

    [JsonPropertyName("target")]
    public string Target { get; init; } = string.Empty;
}

public sealed class NetsantralApiResponse
{
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("code")]
    public string? Code { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("unique_id")]
    public string? UniqueId { get; init; }

    [JsonPropertyName("data")]
    public JsonElement? Data { get; init; }
}

public interface INetsantralClient
{
    Task<NetsantralApiResponse> OriginateAsync(OriginateCallRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default);
    Task<NetsantralApiResponse> LinkupAsync(LinkupCallRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default);
    Task<NetsantralApiResponse> HangupAsync(string uniqueId, string? serviceNumber = null, CancellationToken cancellationToken = default);
    Task<NetsantralApiResponse> RedirectAsync(RedirectCallRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default);
    Task<NetsantralApiResponse> AddToQueueAsync(QueueMemberRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default);
    Task<NetsantralApiResponse> RemoveFromQueueAsync(QueueMemberRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default);
    Task<NetsantralApiResponse> GetCallRecordsAsync(DateTimeOffset startDate, DateTimeOffset stopDate, string? serviceNumber = null, int page = 1, CancellationToken cancellationToken = default);
}

public sealed class NetsantralClient : INetsantralClient
{
    private readonly NetGsmHttpExecutor _http;
    private readonly NetGsmOptions _options;

    public NetsantralClient(NetGsmHttpExecutor http, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public Task<NetsantralApiResponse> OriginateAsync(OriginateCallRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateExtension(request.Extension);
        if (request.RingTimeout is < 5 or > 120)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "RingTimeout must be between 5 and 120 seconds.");
        }

        var payload = new OriginateCallRequest
        {
            Extension = request.Extension.Trim(),
            Called = PhoneNumberNormalizer.Normalize(request.Called, PhoneNumberFormatMode.LegacyTurkeyTenDigit),
            RingTimeout = request.RingTimeout
        };
        return ExecuteCrmAsync("originate", payload, serviceNumber, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    public Task<NetsantralApiResponse> LinkupAsync(LinkupCallRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateExtension(request.Extension);
        var payload = new LinkupCallRequest
        {
            Extension = request.Extension.Trim(),
            Called = PhoneNumberNormalizer.Normalize(request.Called, PhoneNumberFormatMode.LegacyTurkeyTenDigit),
            WarningFile = request.WarningFile,
            WarningRemainingSecond = request.WarningRemainingSecond
        };
        return ExecuteCrmAsync("linkup", payload, serviceNumber, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    public Task<NetsantralApiResponse> HangupAsync(string uniqueId, string? serviceNumber = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(uniqueId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "UniqueId is required to hang up a call.");
        }

        return ExecuteCrmAsync("hangup", new { unique_id = uniqueId.Trim() }, serviceNumber, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<NetsantralApiResponse> RedirectAsync(RedirectCallRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.UniqueId) || string.IsNullOrWhiteSpace(request.Target))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "UniqueId and Target are required to redirect a call.");
        }

        return ExecuteCrmAsync("redirect", request, serviceNumber, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<NetsantralApiResponse> AddToQueueAsync(QueueMemberRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateQueueRequest(request);
        return ExecuteCrmAsync("queueaddnumber", request, serviceNumber, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<NetsantralApiResponse> RemoveFromQueueAsync(QueueMemberRequest request, string? serviceNumber = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateQueueRequest(request);
        return ExecuteCrmAsync("queuedelnumber", request, serviceNumber, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public async Task<NetsantralApiResponse> GetCallRecordsAsync(
        DateTimeOffset startDate,
        DateTimeOffset stopDate,
        string? serviceNumber = null,
        int page = 1,
        CancellationToken cancellationToken = default)
    {
        EnsureAuthConfigured();
        TimezoneHelper.ValidateDateRange(startDate, stopDate);
        if (page < 1)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Page must be >= 1.");
        }

        var svc = ResolveServiceNumber(serviceNumber);
        var qs = $"service_number={Uri.EscapeDataString(svc)}&start_date={Uri.EscapeDataString(TimezoneHelper.FormatIso8601Turkey(startDate))}&end_date={Uri.EscapeDataString(TimezoneHelper.FormatIso8601Turkey(stopDate))}&page={page}";
        var uri = new Uri(_options.ResolveNetsippBaseUri(), $"reports/calls?{qs}");

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(HttpMethod.Get, uri);
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.NetsippApiKey);
                return Task.FromResult(req);
            },
            service: "NETSIPP",
            apiVersion: "V1",
            endpointName: "reports/calls",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        return ParseAndCheck(raw, "reports/calls");
    }

    private async Task<NetsantralApiResponse> ExecuteCrmAsync<TPayload>(
        string command,
        TPayload payload,
        string? serviceNumber,
        EndpointSafetyClass safetyClass,
        CancellationToken cancellationToken)
    {
        EnsureAuthConfigured();
        var svc = ResolveServiceNumber(serviceNumber);
        var uri = new Uri(_options.ResolveNetsippBaseUri(), $"crm/{Uri.EscapeDataString(svc)}/{command}");

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(HttpMethod.Post, uri)
                {
                    Content = _http.CreateJsonContent(payload)
                };
                req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.NetsippApiKey);
                return Task.FromResult(req);
            },
            service: "NETSIPP",
            apiVersion: "V1",
            endpointName: $"crm/{command}",
            safetyClass: safetyClass,
            cancellationToken: cancellationToken);

        return ParseAndCheck(raw, $"crm/{command}");
    }

    private NetsantralApiResponse ParseAndCheck(NetGsmRawResponse raw, string endpoint)
    {
        var resp = _http.DeserializeJson<NetsantralApiResponse>(raw);
        if (resp.Status.Equals("Error", StringComparison.OrdinalIgnoreCase))
        {
            throw ProviderErrorMapper.Map("NETSIPP", "V1", endpoint, raw.StatusCode, resp.Code, resp.Message, raw.ProviderRequestId, raw.CorrelationId);
        }

        return resp;
    }

    private void EnsureAuthConfigured()
    {
        if (string.IsNullOrWhiteSpace(_options.NetsippApiKey))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "NetGsmOptions.NetsippApiKey is required for Netsipp / Netsantral API.");
        }
    }

    private string ResolveServiceNumber(string? requested)
    {
        var svc = string.IsNullOrWhiteSpace(requested) ? _options.NetsantralTenant : requested.Trim();
        if (string.IsNullOrWhiteSpace(svc))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Netsipp service number or tenant identifier is required.");
        }

        return svc;
    }

    private static void ValidateExtension(string? ext)
    {
        if (string.IsNullOrWhiteSpace(ext) || ext.Trim().Length > 16 || !ext.Trim().All(char.IsLetterOrDigit))
        {
            throw new NetGsmException(NetGsmErrorCodes.CallInvalidExtension, "Invalid PBX extension.");
        }
    }

    private static void ValidateQueueRequest(QueueMemberRequest req)
    {
        if (string.IsNullOrWhiteSpace(req.Queue) || req.Queue.Trim().Length > 64)
        {
            throw new NetGsmException(NetGsmErrorCodes.CallInvalidExtension, "Queue name is required and must be <= 64 characters.");
        }

        ValidateExtension(req.Extension);
    }
}

using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Iys;

public sealed class IysConsentItem
{
    [JsonPropertyName("recipient")]
    public string Recipient { get; init; } = string.Empty;

    [JsonPropertyName("recipientType")]
    public string RecipientType { get; init; } = "BIREYSEL";

    [JsonPropertyName("type")]
    public string Type { get; init; } = "MESAJ";

    [JsonPropertyName("source")]
    public string Source { get; init; } = "HS_WEB";

    [JsonPropertyName("status")]
    public string Status { get; init; } = "ONAY";

    [JsonPropertyName("consentDate")]
    public string ConsentDate { get; init; } = string.Empty;
}

public sealed class IysSaveConsentsRequest
{
    [JsonPropertyName("brandCode")]
    public int BrandCode { get; init; }

    [JsonPropertyName("path")]
    public string? Path { get; init; } = "SMSAPI";

    [JsonPropertyName("refId")]
    public string? RefId { get; init; }

    [JsonPropertyName("permissions")]
    public List<IysConsentItem> Permissions { get; init; } = [];
}

public sealed class IysConsentQueryItem
{
    public string Recipient { get; init; } = string.Empty;
    public string RecipientType { get; init; } = "BIREYSEL";
    public string Type { get; init; } = "MESAJ";
}

public sealed class IysWebhookRequest
{
    [JsonPropertyName("brandCode")]
    public int BrandCode { get; init; }

    [JsonPropertyName("path")]
    public string? Path { get; init; } = "SMSAPI";

    [JsonPropertyName("webhookUrl")]
    public string WebhookUrl { get; init; } = string.Empty;
}

public sealed class IysApiResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("errorCode")]
    public int ErrorCode { get; init; }

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("data")]
    public JsonElement? Data { get; init; }

    [JsonIgnore]
    public string? ThreadId { get; set; }
}

public interface IIysClient
{
    Task<IysApiResponse> SaveConsentsAsync(IysSaveConsentsRequest request, CancellationToken cancellationToken = default);

    Task<IysApiResponse> SearchConsentsAsync(int brandCode, IReadOnlyList<IysConsentQueryItem> queries, string? path = null, string? refId = null, CancellationToken cancellationToken = default);

    Task<IysApiResponse> SaveWebhookAsync(IysWebhookRequest request, bool resolveDns = true, CancellationToken cancellationToken = default);
}

public sealed class IysClient : IIysClient
{
    private static readonly HashSet<string> ValidPaths = new(StringComparer.Ordinal) { "SANTRAL", "SMSAPI", "WEBPORTAL" };
    private static readonly HashSet<string> ValidRecipientTypes = new(StringComparer.Ordinal) { "BIREYSEL", "TACIR" };
    private static readonly HashSet<string> ValidConsentTypes = new(StringComparer.Ordinal) { "ARAMA", "MESAJ", "EPOSTA" };
    private static readonly HashSet<string> ValidStatuses = new(StringComparer.Ordinal) { "ONAY", "RET" };

    private readonly NetGsmHttpExecutor _http;
    private readonly IAuthenticationClient _auth;
    private readonly NetGsmOptions _options;

    public IysClient(NetGsmHttpExecutor http, IAuthenticationClient auth, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public async Task<IysApiResponse> SaveConsentsAsync(IysSaveConsentsRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateBrandCode(request.BrandCode);
        var path = ValidatePath(request.Path);

        if (request.Permissions is null || request.Permissions.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "At least one IYS permission item is required.");
        }

        if (request.Permissions.Count > 500)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, "Maximum 500 permissions allowed per IYS save request.");
        }

        var sanitized = new List<IysConsentItem>(request.Permissions.Count);
        foreach (var item in request.Permissions)
        {
            var rType = item.RecipientType?.Trim().ToUpperInvariant() ?? string.Empty;
            var cType = item.Type?.Trim().ToUpperInvariant() ?? string.Empty;
            var status = item.Status?.Trim().ToUpperInvariant() ?? string.Empty;

            if (!ValidRecipientTypes.Contains(rType))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Invalid IYS recipientType '{item.RecipientType}'. Allowed: BIREYSEL, TACIR.");
            }

            if (!ValidConsentTypes.Contains(cType))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Invalid IYS consent type '{item.Type}'. Allowed: ARAMA, MESAJ, EPOSTA.");
            }

            if (!ValidStatuses.Contains(status))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Invalid IYS status '{item.Status}'. Allowed: ONAY, RET.");
            }

            var recipient = cType == "EPOSTA"
                ? ValidateEmail(item.Recipient)
                : PhoneNumberNormalizer.Normalize(item.Recipient, PhoneNumberFormatMode.E164Any);

            sanitized.Add(new IysConsentItem
            {
                Recipient = recipient,
                RecipientType = rType,
                Type = cType,
                Source = string.IsNullOrWhiteSpace(item.Source) ? "HS_WEB" : item.Source.Trim(),
                Status = status,
                ConsentDate = string.IsNullOrWhiteSpace(item.ConsentDate)
                    ? TimezoneHelper.FormatIysConsentDate(DateTimeOffset.UtcNow)
                    : item.ConsentDate.Trim()
            });
        }

        var payload = new IysSaveConsentsRequest
        {
            BrandCode = request.BrandCode,
            Path = path,
            RefId = request.RefId,
            Permissions = sanitized
        };

        var uri = new Uri(_options.ResolveIysBaseUri(), "consents");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = _http.CreateJsonContent(payload) }),
            service: "IYS",
            apiVersion: "V1",
            endpointName: "consents",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

        return ParseAndValidateEnvelope(raw, "consents");
    }

    public async Task<IysApiResponse> SearchConsentsAsync(
        int brandCode,
        IReadOnlyList<IysConsentQueryItem> queries,
        string? path = null,
        string? refId = null,
        CancellationToken cancellationToken = default)
    {
        ValidateBrandCode(brandCode);
        ArgumentNullException.ThrowIfNull(queries);
        if (queries.Count == 0 || queries.Count > 1000)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "IYS search requires between 1 and 1000 query items.");
        }

        var validPath = ValidatePath(path);
        var qs = new List<string> { $"brandCode={brandCode}" };
        if (validPath is not null)
        {
            qs.Add($"path={Uri.EscapeDataString(validPath)}");
        }

        if (!string.IsNullOrWhiteSpace(refId))
        {
            qs.Add($"refId={Uri.EscapeDataString(refId.Trim())}");
        }

        if (queries.Count == 1)
        {
            var q = queries[0];
            var cType = q.Type.Trim().ToUpperInvariant();
            var rec = cType == "EPOSTA" ? ValidateEmail(q.Recipient) : PhoneNumberNormalizer.Normalize(q.Recipient, PhoneNumberFormatMode.E164Any);
            qs.Add($"recipient={Uri.EscapeDataString(rec)}");
            qs.Add($"recipientType={Uri.EscapeDataString(q.RecipientType.Trim().ToUpperInvariant())}");
            qs.Add($"type={Uri.EscapeDataString(cType)}");
        }
        else
        {
            for (var i = 0; i < queries.Count; i++)
            {
                var q = queries[i];
                var cType = q.Type.Trim().ToUpperInvariant();
                var rec = cType == "EPOSTA" ? ValidateEmail(q.Recipient) : PhoneNumberNormalizer.Normalize(q.Recipient, PhoneNumberFormatMode.E164Any);
                qs.Add($"data[{i}][recipient]={Uri.EscapeDataString(rec)}");
                qs.Add($"data[{i}][recipientType]={Uri.EscapeDataString(q.RecipientType.Trim().ToUpperInvariant())}");
                qs.Add($"data[{i}][type]={Uri.EscapeDataString(cType)}");
            }
        }

        var uri = new Uri(_options.ResolveIysBaseUri(), "consents?" + string.Join('&', qs));
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Get, uri)),
            service: "IYS",
            apiVersion: "V1",
            endpointName: "consents",
            safetyClass: EndpointSafetyClass.SafeRead,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

        return ParseAndValidateEnvelope(raw, "consents");
    }

    public async Task<IysApiResponse> SaveWebhookAsync(IysWebhookRequest request, bool resolveDns = true, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateBrandCode(request.BrandCode);
        var validPath = ValidatePath(request.Path);
        var validUrl = await WebhookUrlValidator.ValidateAsync(request.WebhookUrl, resolveDns, requireHttps: false, cancellationToken);

        var payload = new IysWebhookRequest
        {
            BrandCode = request.BrandCode,
            Path = validPath,
            WebhookUrl = validUrl.ToString()
        };

        var uri = new Uri(_options.ResolveIysBaseUri(), "webhooks");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = _http.CreateJsonContent(payload) }),
            service: "IYS",
            apiVersion: "V1",
            endpointName: "webhooks",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

        return ParseAndValidateEnvelope(raw, "webhooks");
    }

    private IysApiResponse ParseAndValidateEnvelope(NetGsmRawResponse raw, string endpoint)
    {
        var resp = _http.DeserializeJson<IysApiResponse>(raw);
        resp.ThreadId = raw.ProviderRequestId;
        if (!resp.Success || resp.ErrorCode != 0)
        {
            throw ProviderErrorMapper.Map("IYS", "V1", endpoint, raw.StatusCode, resp.ErrorCode.ToString(System.Globalization.CultureInfo.InvariantCulture), resp.Message, raw.ProviderRequestId, raw.CorrelationId);
        }

        return resp;
    }

    private static void ValidateBrandCode(int brandCode)
    {
        if (brandCode < 1)
        {
            throw new NetGsmException(NetGsmErrorCodes.IysInvalidBrandCode, "IYS brandCode must be a positive integer.");
        }
    }

    private static string? ValidatePath(string? path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return "SMSAPI";
        }

        var upper = path.Trim().ToUpperInvariant();
        if (!ValidPaths.Contains(upper))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Invalid IYS path '{path}'. Allowed: SANTRAL, SMSAPI, WEBPORTAL.");
        }

        return upper;
    }

    private static string ValidateEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email) || !email.Contains('@', StringComparison.Ordinal) || email.Length > 255)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDataFormat, "Invalid email address for IYS EPOSTA consent.");
        }

        return email.Trim();
    }
}

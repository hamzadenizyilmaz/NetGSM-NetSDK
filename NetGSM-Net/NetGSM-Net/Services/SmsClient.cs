using System.Net.Http.Headers;
using System.Text;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Sms;

public interface ISmsClient
{
    Task<SmsSendResponse> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default);

    Task<SmsSendResponse> SendToDirectoryAsync(SmsDirectorySendRequest request, CancellationToken cancellationToken = default);

    Task<SmsSendResponse> SendFromTemplateAsync(SmsTemplateSendRequest request, CancellationToken cancellationToken = default);

    Task CancelJobAsync(string jobId, CancellationToken cancellationToken = default);

    Task<SmsLengthResponse> MeasureLengthAsync(SmsLengthRequest request, CancellationToken cancellationToken = default);

    Task<SmsSendersResponse> ListSendersAsync(CancellationToken cancellationToken = default);

    Task<SmsDefaultSenderResponse> GetDefaultSenderAsync(CancellationToken cancellationToken = default);

    Task SetDefaultSenderAsync(string senderName, CancellationToken cancellationToken = default);

    Task<SmsTemplatesResponse> ListTemplatesAsync(string? type = null, int page = 0, int? size = null, CancellationToken cancellationToken = default);

    Task<SmsReportResponse> GetReportsAsync(IEnumerable<string>? jobIds = null, DateTimeOffset? startAt = null, DateTimeOffset? stopAt = null, int page = 0, CancellationToken cancellationToken = default);

    Task<SmsStatsResponse> GetStatsAsync(string jobId, string? month = null, CancellationToken cancellationToken = default);

    Task<SmsInboxResponse> GetInboxAsync(DateTimeOffset? startAt = null, DateTimeOffset? stopAt = null, CancellationToken cancellationToken = default);

    Task<SmsBlacklistResponse> GetBlacklistAsync(string? phoneNumber = null, int page = 0, CancellationToken cancellationToken = default);

    Task<SmsBlacklistAddResponse> AddToBlacklistAsync(IEnumerable<string> numbers, CancellationToken cancellationToken = default);

    Task<SmsBlacklistRemoveResponse> RemoveFromBlacklistAsync(IEnumerable<string> numbers, CancellationToken cancellationToken = default);

    Task<SmsV2SendResponse> SendV2CompatAsync(SmsV2SendRequest request, CancellationToken cancellationToken = default);
}

public sealed class SmsClient : ISmsClient
{
    private readonly NetGsmHttpExecutor _http;
    private readonly IAuthenticationClient _auth;
    private readonly NetGsmOptions _options;

    public SmsClient(NetGsmHttpExecutor http, IAuthenticationClient auth, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _auth = auth ?? throw new ArgumentNullException(nameof(auth));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public async Task<SmsSendResponse> SendAsync(SmsSendRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var sender = ResolveSender(request.Sender);
        if (request.Messages is null || request.Messages.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList, "At least one SMS message entry is required.");
        }

        if (request.Messages.Count > 1_000_000)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, "Maximum 1,000,000 messages allowed per SMS v3 request.");
        }

        var normalizedMessages = new List<SmsMessageItem>(request.Messages.Count);
        foreach (var item in request.Messages)
        {
            if (string.IsNullOrWhiteSpace(item.Text))
            {
                throw new NetGsmException(NetGsmErrorCodes.SmsInvalidMessage, "SMS message text cannot be empty.");
            }

            var normalizedPhone = PhoneNumberNormalizer.Normalize(item.Recipient, PhoneNumberFormatMode.E164Any);
            normalizedMessages.Add(new SmsMessageItem { Text = item.Text, Recipient = normalizedPhone });
        }

        var sanitizedPayload = new SmsSendRequest
        {
            Sender = sender,
            Messages = normalizedMessages,
            Encoding = ValidateEncoding(request.Encoding),
            StartAt = request.StartAt,
            StopAt = request.StopAt,
            IysFilter = request.IysFilter,
            PartnerCode = request.PartnerCode,
            ReferenceId = request.ReferenceId,
            AppName = request.AppName
        };

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "send");
        var raw = await ExecuteBearerAsync(
            HttpMethod.Post, uri, "send", EndpointSafetyClass.NonIdempotentPaid,
            () => _http.CreateJsonContent(sanitizedPayload), cancellationToken);

        return _http.DeserializeJson<SmsSendResponse>(raw);
    }

    public async Task<SmsSendResponse> SendToDirectoryAsync(SmsDirectorySendRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sender = ResolveSender(request.Sender);
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsInvalidMessage, "Directory SMS text cannot be empty.");
        }

        if (request.GroupIds is null || request.GroupIds.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList, "At least one directory groupId is required.");
        }

        var payload = new SmsDirectorySendRequest
        {
            Sender = sender,
            Text = request.Text,
            GroupIds = request.GroupIds,
            Encoding = ValidateEncoding(request.Encoding),
            StartAt = request.StartAt,
            StopAt = request.StopAt,
            IysFilter = request.IysFilter,
            ReferenceId = request.ReferenceId
        };

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "directory/send");
        var raw = await ExecuteBearerAsync(
            HttpMethod.Post, uri, "directory/send", EndpointSafetyClass.NonIdempotentPaid,
            () => _http.CreateJsonContent(payload), cancellationToken);

        return _http.DeserializeJson<SmsSendResponse>(raw);
    }

    public async Task<SmsSendResponse> SendFromTemplateAsync(SmsTemplateSendRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var sender = ResolveSender(request.Sender);
        if (request.Templates is null || request.Templates.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList, "At least one template recipient item is required.");
        }

        if (request.Templates.Count > 20)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, "Maximum 20 template items allowed per /sms/v3/send/template request.");
        }

        var items = new List<SmsTemplateSendItem>(request.Templates.Count);
        foreach (var t in request.Templates)
        {
            if (t.TemplateId < 1)
            {
                throw new NetGsmException(NetGsmErrorCodes.SmsInvalidTemplate, "TemplateId must be >= 1.");
            }

            items.Add(new SmsTemplateSendItem
            {
                TemplateId = t.TemplateId,
                Recipient = PhoneNumberNormalizer.Normalize(t.Recipient, PhoneNumberFormatMode.E164Any),
                Parameters = t.Parameters ?? []
            });
        }

        var payload = new SmsTemplateSendRequest
        {
            Sender = sender,
            Templates = items,
            StartAt = request.StartAt,
            StopAt = request.StopAt,
            IysFilter = request.IysFilter,
            ReferenceId = request.ReferenceId
        };

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "send/template");
        var raw = await ExecuteBearerAsync(
            HttpMethod.Post, uri, "send/template", EndpointSafetyClass.NonIdempotentPaid,
            () => _http.CreateJsonContent(payload), cancellationToken);

        return _http.DeserializeJson<SmsSendResponse>(raw);
    }

    public async Task CancelJobAsync(string jobId, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jobId) || jobId.Trim().Length > 64)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "JobId is required and must be <= 64 characters.");
        }

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "cancel");
        await ExecuteBearerAsync(
            HttpMethod.Post, uri, "cancel", EndpointSafetyClass.IdempotentWrite,
            () => _http.CreateJsonContent(new { jobId = jobId.Trim() }), cancellationToken);
    }

    public async Task<SmsLengthResponse> MeasureLengthAsync(SmsLengthRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var enc = ValidateEncoding(request.Encoding) ?? "DEFAULT";
        var payload = new SmsLengthRequest
        {
            Text = request.Text ?? string.Empty,
            Encoding = enc,
            AlphanumericSender = request.AlphanumericSender
        };

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "length");
        var raw = await ExecuteBearerAsync(
            HttpMethod.Post, uri, "length", EndpointSafetyClass.SafeRead,
            () => _http.CreateJsonContent(payload), cancellationToken);

        return _http.DeserializeJson<SmsLengthResponse>(raw);
    }

    public async Task<SmsSendersResponse> ListSendersAsync(CancellationToken cancellationToken = default)
    {
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "senders");
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "senders", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsSendersResponse>(raw);
    }

    public async Task<SmsDefaultSenderResponse> GetDefaultSenderAsync(CancellationToken cancellationToken = default)
    {
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "senders/default");
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "senders/default", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsDefaultSenderResponse>(raw);
    }

    public async Task SetDefaultSenderAsync(string senderName, CancellationToken cancellationToken = default)
    {
        var sender = ResolveSender(senderName);
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "senders/default");
        await ExecuteBearerAsync(
            HttpMethod.Put, uri, "senders/default", EndpointSafetyClass.IdempotentWrite,
            () => _http.CreateJsonContent(new { sender }), cancellationToken);
    }

    public async Task<SmsTemplatesResponse> ListTemplatesAsync(string? type = null, int page = 0, int? size = null, CancellationToken cancellationToken = default)
    {
        if (page < 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Page must be >= 0.");
        }

        var qs = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(type))
        {
            qs.Add($"type={Uri.EscapeDataString(type.Trim())}");
        }

        if (size.HasValue)
        {
            if (size.Value < 1 || size.Value > 100)
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Size must be between 1 and 100.");
            }

            qs.Add($"size={size.Value}");
        }

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "templates?" + string.Join('&', qs));
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "templates", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsTemplatesResponse>(raw);
    }

    public async Task<SmsReportResponse> GetReportsAsync(
        IEnumerable<string>? jobIds = null,
        DateTimeOffset? startAt = null,
        DateTimeOffset? stopAt = null,
        int page = 0,
        CancellationToken cancellationToken = default)
    {
        if (page < 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Page must be >= 0.");
        }

        if (startAt.HasValue ^ stopAt.HasValue)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDateRange, "startAt and stopAt must be provided together.");
        }

        if (startAt.HasValue && stopAt.HasValue)
        {
            TimezoneHelper.ValidateDateRange(startAt.Value, stopAt.Value, TimeSpan.FromDays(31));
        }

        var qs = new List<string> { $"page={page}" };
        if (jobIds is not null)
        {
            var ids = jobIds.Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x.Trim()).ToList();
            if (ids.Count > 0)
            {
                qs.Add($"jobIds={Uri.EscapeDataString(string.Join(',', ids))}");
            }
        }

        if (startAt.HasValue && stopAt.HasValue)
        {
            qs.Add($"startAt={Uri.EscapeDataString(TimezoneHelper.FormatIso8601Turkey(startAt.Value))}");
            qs.Add($"stopAt={Uri.EscapeDataString(TimezoneHelper.FormatIso8601Turkey(stopAt.Value))}");
        }

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "report?" + string.Join('&', qs));
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "report", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsReportResponse>(raw);
    }

    public async Task<SmsStatsResponse> GetStatsAsync(string jobId, string? month = null, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(jobId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "JobId is required for GET /sms/v3/stats.");
        }

        var qs = $"jobId={Uri.EscapeDataString(jobId.Trim())}";
        if (!string.IsNullOrWhiteSpace(month))
        {
            qs += $"&month={Uri.EscapeDataString(month.Trim())}";
        }

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), $"stats?{qs}");
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "stats", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsStatsResponse>(raw);
    }

    public async Task<SmsInboxResponse> GetInboxAsync(DateTimeOffset? startAt = null, DateTimeOffset? stopAt = null, CancellationToken cancellationToken = default)
    {
        if (startAt.HasValue ^ stopAt.HasValue)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDateRange, "startAt and stopAt must be provided together.");
        }

        var qs = new List<string>();
        if (startAt.HasValue && stopAt.HasValue)
        {
            TimezoneHelper.ValidateDateRange(startAt.Value, stopAt.Value, TimeSpan.FromDays(31));
            qs.Add($"startAt={Uri.EscapeDataString(TimezoneHelper.FormatIso8601Turkey(startAt.Value))}");
            qs.Add($"stopAt={Uri.EscapeDataString(TimezoneHelper.FormatIso8601Turkey(stopAt.Value))}");
        }

        var relative = qs.Count > 0 ? "inbox?" + string.Join('&', qs) : "inbox";
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), relative);
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "inbox", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsInboxResponse>(raw);
    }

    public async Task<SmsBlacklistResponse> GetBlacklistAsync(string? phoneNumber = null, int page = 0, CancellationToken cancellationToken = default)
    {
        if (page < 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Page must be >= 0.");
        }

        var qs = new List<string> { $"page={page}" };
        if (!string.IsNullOrWhiteSpace(phoneNumber))
        {
            var normalized = PhoneNumberNormalizer.Normalize(phoneNumber, PhoneNumberFormatMode.TurkeyGsmE164Only);
            qs.Add($"number={Uri.EscapeDataString(normalized)}");
        }

        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "blacklist?" + string.Join('&', qs));
        var raw = await ExecuteBearerAsync(HttpMethod.Get, uri, "blacklist", EndpointSafetyClass.SafeRead, null, cancellationToken);
        return _http.DeserializeJson<SmsBlacklistResponse>(raw);
    }

    public async Task<SmsBlacklistAddResponse> AddToBlacklistAsync(IEnumerable<string> numbers, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeBlacklistBatch(numbers);
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "blacklist");
        var raw = await ExecuteBearerAsync(
            HttpMethod.Post, uri, "blacklist", EndpointSafetyClass.IdempotentWrite,
            () => _http.CreateJsonContent(new { numbers = normalized }), cancellationToken);
        return _http.DeserializeJson<SmsBlacklistAddResponse>(raw);
    }

    public async Task<SmsBlacklistRemoveResponse> RemoveFromBlacklistAsync(IEnumerable<string> numbers, CancellationToken cancellationToken = default)
    {
        var normalized = NormalizeBlacklistBatch(numbers);
        var uri = new Uri(_options.ResolveSmsV3BaseUri(), "blacklist");
        var raw = await ExecuteBearerAsync(
            HttpMethod.Delete, uri, "blacklist", EndpointSafetyClass.IdempotentWrite,
            () => _http.CreateJsonContent(new { numbers = normalized }), cancellationToken);
        return _http.DeserializeJson<SmsBlacklistRemoveResponse>(raw);
    }

    public async Task<SmsV2SendResponse> SendV2CompatAsync(SmsV2SendRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(_options.Username) || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "Username and Password are required for SMS REST v2 compatibility API.");
        }

        var header = ResolveSender(request.MsgHeader);
        if (request.Messages is null || request.Messages.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList, "At least one SMS v2 message item is required.");
        }

        var items = request.Messages.Select(m =>
        {
            if (string.IsNullOrWhiteSpace(m.Msg))
            {
                throw new NetGsmException(NetGsmErrorCodes.SmsInvalidMessage, "SMS message text cannot be empty.");
            }

            return new SmsV2MessageItem
            {
                Msg = m.Msg,
                No = PhoneNumberNormalizer.Normalize(m.No, PhoneNumberFormatMode.LegacyTurkeyTenDigit)
            };
        }).ToList();

        var payload = new SmsV2SendRequest
        {
            MsgHeader = header,
            Messages = items,
            Encoding = request.Encoding,
            IysFilter = request.IysFilter,
            PartnerCode = request.PartnerCode
        };

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "sms/rest/v2/send");
        var basicToken = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.Username}:{_options.Password}"));

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(HttpMethod.Post, uri)
                {
                    Content = _http.CreateJsonContent(payload)
                };
                req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicToken);
                return Task.FromResult(req);
            },
            service: "SMS",
            apiVersion: "V2",
            endpointName: "sms/rest/v2/send",
            safetyClass: EndpointSafetyClass.NonIdempotentPaid,
            cancellationToken: cancellationToken);

        var parsed = _http.DeserializeJson<SmsV2SendResponse>(raw);
        if (!string.Equals(parsed.Code, "00", StringComparison.Ordinal))
        {
            throw ProviderErrorMapper.Map("SMS", "V2", "sms/rest/v2/send", raw.StatusCode, parsed.Code, parsed.Description, raw.ProviderRequestId, raw.CorrelationId);
        }

        return parsed;
    }

    private Task<NetGsmRawResponse> ExecuteBearerAsync(
        HttpMethod method,
        Uri uri,
        string endpointName,
        EndpointSafetyClass safetyClass,
        Func<HttpContent>? contentFactory,
        CancellationToken cancellationToken)
        => _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(method, uri);
                if (contentFactory is not null)
                {
                    req.Content = contentFactory();
                }

                return Task.FromResult(req);
            },
            service: "SMS",
            apiVersion: "V3",
            endpointName: endpointName,
            safetyClass: safetyClass,
            bearerTokenProvider: ct => _auth.GetValidAccessTokenAsync(false, null, ct),
            refreshBearerTokenOnUnauthorized: (failed, ct) => _auth.GetValidAccessTokenAsync(true, failed, ct),
            cancellationToken: cancellationToken);

    private string ResolveSender(string? requested)
    {
        var sender = string.IsNullOrWhiteSpace(requested) ? _options.DefaultSender : requested;
        if (string.IsNullOrWhiteSpace(sender))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsInvalidSenderHeader, "Sender header is required.");
        }

        if (sender.Length > 35)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, "Sender header cannot exceed 35 characters.");
        }

        return sender;
    }

    private static string? ValidateEncoding(string? encoding)
    {
        if (string.IsNullOrWhiteSpace(encoding))
        {
            return null;
        }

        var upper = encoding.Trim().ToUpperInvariant();
        if (upper is not ("DEFAULT" or "TURKISH" or "UNICODE"))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEncodingError, $"Invalid SMS v3 encoding '{encoding}'. Allowed: DEFAULT, TURKISH, UNICODE.");
        }

        return upper;
    }

    private static List<string> NormalizeBlacklistBatch(IEnumerable<string> numbers)
    {
        ArgumentNullException.ThrowIfNull(numbers);
        var list = numbers.Select(n => PhoneNumberNormalizer.Normalize(n, PhoneNumberFormatMode.TurkeyGsmE164Only)).Distinct().ToList();
        if (list.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList, "At least one Turkish GSM number (+905XXXXXXXXX) is required.");
        }

        if (list.Count > 100)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, "Maximum 100 numbers permitted per blacklist operation.");
        }

        return list;
    }
}

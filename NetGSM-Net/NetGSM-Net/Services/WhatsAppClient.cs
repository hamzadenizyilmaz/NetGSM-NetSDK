using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.WhatsApp;

public sealed class WhatsAppTextRequest
{
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    [JsonPropertyName("to")]
    public string To { get; init; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("previewUrl")]
    public bool? PreviewUrl { get; init; }
}

public sealed class WhatsAppTemplateRequest
{
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    [JsonPropertyName("to")]
    public string To { get; init; } = string.Empty;

    [JsonPropertyName("templateName")]
    public string TemplateName { get; init; } = string.Empty;

    [JsonPropertyName("language")]
    public string Language { get; init; } = "tr";

    [JsonPropertyName("parameters")]
    public List<string>? Parameters { get; init; }
}

public sealed class WhatsAppMediaRequest
{
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    [JsonPropertyName("to")]
    public string To { get; init; } = string.Empty;

    [JsonPropertyName("mediaUrl")]
    public string MediaUrl { get; init; } = string.Empty;

    [JsonPropertyName("caption")]
    public string? Caption { get; init; }

    [JsonPropertyName("fileName")]
    public string? FileName { get; init; }
}

public sealed class WhatsAppLocationRequest
{
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    [JsonPropertyName("to")]
    public string To { get; init; } = string.Empty;

    [JsonPropertyName("latitude")]
    public decimal Latitude { get; init; }

    [JsonPropertyName("longitude")]
    public decimal Longitude { get; init; }

    [JsonPropertyName("name")]
    public string? Name { get; init; }

    [JsonPropertyName("address")]
    public string? Address { get; init; }
}

public sealed class WhatsAppReactionRequest
{
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    [JsonPropertyName("to")]
    public string To { get; init; } = string.Empty;

    [JsonPropertyName("messageId")]
    public string MessageId { get; init; } = string.Empty;

    [JsonPropertyName("emoji")]
    public string Emoji { get; init; } = string.Empty;
}

public sealed class WhatsAppMarkAsReadRequest
{
    [JsonPropertyName("from")]
    public string From { get; init; } = string.Empty;

    [JsonPropertyName("messageId")]
    public string MessageId { get; init; } = string.Empty;
}

public sealed class WhatsAppMessageListRequest
{
    [JsonPropertyName("from")]
    public string? From { get; init; }

    [JsonPropertyName("to")]
    public string? To { get; init; }

    [JsonPropertyName("startDate")]
    public string? StartDate { get; init; }

    [JsonPropertyName("endDate")]
    public string? EndDate { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; } = 1;
}

public sealed class WhatsAppTemplateManageRequest
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = "UTILITY";

    [JsonPropertyName("language")]
    public string Language { get; init; } = "tr";

    [JsonPropertyName("body")]
    public string Body { get; init; } = string.Empty;
}

public sealed class WhatsAppProfileUpdateRequest
{
    [JsonPropertyName("about")]
    public string? About { get; init; }

    [JsonPropertyName("address")]
    public string? Address { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("email")]
    public string? Email { get; init; }

    [JsonPropertyName("website")]
    public string? Website { get; init; }
}

public sealed class WhatsAppApiResponse
{
    [JsonPropertyName("status")]
    public bool Status { get; init; }

    [JsonPropertyName("message")]
    public string? Message { get; init; }

    [JsonPropertyName("messageId")]
    public string? MessageId { get; init; }

    [JsonPropertyName("data")]
    public JsonElement? Data { get; init; }
}

public interface IWhatsAppClient
{
    Task<WhatsAppApiResponse> SendTextAsync(WhatsAppTextRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendTemplateAsync(WhatsAppTemplateRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendImageAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendVideoAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendDocumentAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendAudioAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendLocationAsync(WhatsAppLocationRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SendReactionAsync(WhatsAppReactionRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> MarkAsReadAsync(WhatsAppMarkAsReadRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> ListMessagesAsync(WhatsAppMessageListRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> ListTemplatesAsync(CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> CreateTemplateAsync(WhatsAppTemplateManageRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> UpdateTemplateAsync(WhatsAppTemplateManageRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> RemoveTemplateAsync(string templateName, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> GetBusinessProfileAsync(CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> UpdateBusinessProfileAsync(WhatsAppProfileUpdateRequest request, CancellationToken cancellationToken = default);
    Task<WhatsAppApiResponse> SetTwoStepVerificationAsync(string pin, CancellationToken cancellationToken = default);
}

public sealed class WhatsAppClient : IWhatsAppClient
{
    private readonly NetGsmHttpExecutor _http;
    private readonly NetGsmOptions _options;

    public WhatsAppClient(NetGsmHttpExecutor http, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public Task<WhatsAppApiResponse> SendTextAsync(WhatsAppTextRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Text))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "WhatsApp text message cannot be empty.");
        }

        var payload = new WhatsAppTextRequest
        {
            From = NormalizeWaPhone(request.From),
            To = NormalizeWaPhone(request.To),
            Text = request.Text.Trim(),
            PreviewUrl = request.PreviewUrl
        };
        return SendJsonAsync(HttpMethod.Post, "messages/text", payload, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    public Task<WhatsAppApiResponse> SendTemplateAsync(WhatsAppTemplateRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.TemplateName))
        {
            throw new NetGsmException(NetGsmErrorCodes.WaInvalidTemplate, "WhatsApp templateName is required.");
        }

        var payload = new WhatsAppTemplateRequest
        {
            From = NormalizeWaPhone(request.From),
            To = NormalizeWaPhone(request.To),
            TemplateName = request.TemplateName.Trim(),
            Language = string.IsNullOrWhiteSpace(request.Language) ? "tr" : request.Language.Trim(),
            Parameters = request.Parameters
        };
        return SendJsonAsync(HttpMethod.Post, "messages/template", payload, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    public Task<WhatsAppApiResponse> SendImageAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default)
        => SendMediaAsync("messages/image", request, cancellationToken);

    public Task<WhatsAppApiResponse> SendVideoAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default)
        => SendMediaAsync("messages/video", request, cancellationToken);

    public Task<WhatsAppApiResponse> SendDocumentAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default)
        => SendMediaAsync("messages/document", request, cancellationToken);

    public Task<WhatsAppApiResponse> SendAudioAsync(WhatsAppMediaRequest request, CancellationToken cancellationToken = default)
        => SendMediaAsync("messages/audio", request, cancellationToken);

    public Task<WhatsAppApiResponse> SendLocationAsync(WhatsAppLocationRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (request.Latitude is < -90m or > 90m || request.Longitude is < -180m or > 180m)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, "Latitude must be [-90, 90] and Longitude must be [-180, 180].");
        }

        var payload = new WhatsAppLocationRequest
        {
            From = NormalizeWaPhone(request.From),
            To = NormalizeWaPhone(request.To),
            Latitude = request.Latitude,
            Longitude = request.Longitude,
            Name = request.Name,
            Address = request.Address
        };
        return SendJsonAsync(HttpMethod.Post, "messages/location", payload, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    public Task<WhatsAppApiResponse> SendReactionAsync(WhatsAppReactionRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.MessageId) || string.IsNullOrWhiteSpace(request.Emoji))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "MessageId and Emoji are required for WhatsApp reaction.");
        }

        var payload = new WhatsAppReactionRequest
        {
            From = NormalizeWaPhone(request.From),
            To = NormalizeWaPhone(request.To),
            MessageId = request.MessageId.Trim(),
            Emoji = request.Emoji.Trim()
        };
        return SendJsonAsync(HttpMethod.Post, "messages/replyReaction", payload, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    public Task<WhatsAppApiResponse> MarkAsReadAsync(WhatsAppMarkAsReadRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.MessageId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "MessageId is required to mark WhatsApp message as read.");
        }

        var payload = new WhatsAppMarkAsReadRequest
        {
            From = NormalizeWaPhone(request.From),
            MessageId = request.MessageId.Trim()
        };
        return SendJsonAsync(HttpMethod.Post, "messages/markAsRead", payload, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<WhatsAppApiResponse> ListMessagesAsync(WhatsAppMessageListRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendJsonAsync(HttpMethod.Post, "messages/list", request, EndpointSafetyClass.SafeRead, cancellationToken);
    }

    public Task<WhatsAppApiResponse> ListTemplatesAsync(CancellationToken cancellationToken = default)
        => SendJsonAsync<object?>(HttpMethod.Get, "template/list", null, EndpointSafetyClass.SafeRead, cancellationToken);

    public Task<WhatsAppApiResponse> CreateTemplateAsync(WhatsAppTemplateManageRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Body))
        {
            throw new NetGsmException(NetGsmErrorCodes.WaInvalidTemplate, "Template name and body are required.");
        }

        return SendJsonAsync(HttpMethod.Post, "template/create", request, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<WhatsAppApiResponse> UpdateTemplateAsync(WhatsAppTemplateManageRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.Name))
        {
            throw new NetGsmException(NetGsmErrorCodes.WaInvalidTemplate, "Template name is required.");
        }

        return SendJsonAsync(HttpMethod.Post, "template/update", request, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<WhatsAppApiResponse> RemoveTemplateAsync(string templateName, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(templateName))
        {
            throw new NetGsmException(NetGsmErrorCodes.WaInvalidTemplate, "Template name is required.");
        }

        return SendJsonAsync(HttpMethod.Post, "template/remove", new { name = templateName.Trim() }, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<WhatsAppApiResponse> GetBusinessProfileAsync(CancellationToken cancellationToken = default)
        => SendJsonAsync<object?>(HttpMethod.Get, "profile/setting", null, EndpointSafetyClass.SafeRead, cancellationToken);

    public Task<WhatsAppApiResponse> UpdateBusinessProfileAsync(WhatsAppProfileUpdateRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        return SendJsonAsync(HttpMethod.Post, "profile/setting", request, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    public Task<WhatsAppApiResponse> SetTwoStepVerificationAsync(string pin, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pin) || pin.Trim().Length != 6 || !pin.Trim().All(char.IsAsciiDigit))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDataFormat, "WhatsApp two-step verification PIN must be exactly 6 numeric digits.");
        }

        return SendJsonAsync(HttpMethod.Post, "twoStepVerification", new { pin = pin.Trim() }, EndpointSafetyClass.IdempotentWrite, cancellationToken);
    }

    private Task<WhatsAppApiResponse> SendMediaAsync(string endpoint, WhatsAppMediaRequest request, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (string.IsNullOrWhiteSpace(request.MediaUrl) ||
            !Uri.TryCreate(request.MediaUrl.Trim(), UriKind.Absolute, out var uri) ||
            (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp))
        {
            throw new NetGsmException(NetGsmErrorCodes.WaInvalidMediaFile, "A valid absolute HTTP/HTTPS mediaUrl is required.");
        }

        var payload = new WhatsAppMediaRequest
        {
            From = NormalizeWaPhone(request.From),
            To = NormalizeWaPhone(request.To),
            MediaUrl = uri.ToString(),
            Caption = request.Caption,
            FileName = request.FileName
        };
        return SendJsonAsync(HttpMethod.Post, endpoint, payload, EndpointSafetyClass.NonIdempotentPaid, cancellationToken);
    }

    private async Task<WhatsAppApiResponse> SendJsonAsync<TPayload>(
        HttpMethod method,
        string relativeEndpoint,
        TPayload? payload,
        EndpointSafetyClass safetyClass,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Username) || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "NetGSM Username and Password are required for WhatsApp Business API Basic Auth.");
        }

        var basicToken = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{_options.Username}:{_options.Password}"));
        var uri = new Uri(_options.ResolveWhatsAppBaseUri(), relativeEndpoint);

        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var req = new HttpRequestMessage(method, uri);
                req.Headers.Authorization = new AuthenticationHeaderValue("Basic", basicToken);
                if (payload is not null)
                {
                    req.Content = _http.CreateJsonContent(payload);
                }

                return Task.FromResult(req);
            },
            service: "WHATSAPP",
            apiVersion: "V1",
            endpointName: relativeEndpoint,
            safetyClass: safetyClass,
            cancellationToken: cancellationToken);

        return _http.DeserializeJson<WhatsAppApiResponse>(raw);
    }

    private static string NormalizeWaPhone(string phone)
        => PhoneNumberNormalizer.Normalize(phone, PhoneNumberFormatMode.E164Any).TrimStart('+');
}

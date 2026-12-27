using System.Globalization;
using System.Net.Http.Headers;
using System.Security;
using System.Text;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.VoiceMessage;

public sealed class VoiceMessageStartRequest
{
    public string? Text { get; init; }

    public string? AudioId { get; init; }

    public List<string> Recipients { get; init; } = [];

    public bool CaptureKeyPress { get; init; }

    public DateTimeOffset? StartDate { get; init; }

    public DateTimeOffset? StopDate { get; init; }
}

public sealed record VoiceMessageOperationResult(string RawCode, string? BulkOrAudioId, string RawResponse);

public interface IVoiceMessageClient
{
    Task<VoiceMessageOperationResult> UploadAudioAsync(string fileName, byte[] wavBytes, CancellationToken cancellationToken = default);

    Task<string> ListAudioFilesAsync(DateTimeOffset? startDate = null, DateTimeOffset? stopDate = null, CancellationToken cancellationToken = default);

    Task<VoiceMessageOperationResult> StartVoiceMessageAsync(VoiceMessageStartRequest request, CancellationToken cancellationToken = default);

    Task<string> CancelVoiceMessageAsync(string bulkId, CancellationToken cancellationToken = default);

    Task<string> GetReportAsync(string bulkId, bool includeKeyPress = true, int type = 0, int status = 0, CancellationToken cancellationToken = default);
}

public sealed class VoiceMessageClient : IVoiceMessageClient
{
    public const int MaxAudioSizeBytes = 4 * 1024 * 1024;

    private readonly NetGsmHttpExecutor _http;
    private readonly NetGsmOptions _options;

    public VoiceMessageClient(NetGsmHttpExecutor http, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public async Task<VoiceMessageOperationResult> UploadAudioAsync(string fileName, byte[] wavBytes, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        ArgumentNullException.ThrowIfNull(wavBytes);
        var safeName = SanitizeWavFileName(fileName);

        if (wavBytes.Length == 0 || wavBytes.Length > MaxAudioSizeBytes)
        {
            throw new NetGsmException(NetGsmErrorCodes.VoiceInvalidAudioFile, $"Audio file size must be between 1 byte and {MaxAudioSizeBytes} bytes (4 MB).");
        }

        if (wavBytes.Length < 12 ||
            wavBytes[0] != 'R' || wavBytes[1] != 'I' || wavBytes[2] != 'F' || wavBytes[3] != 'F' ||
            wavBytes[8] != 'W' || wavBytes[9] != 'A' || wavBytes[10] != 'V' || wavBytes[11] != 'E')
        {
            throw new NetGsmException(NetGsmErrorCodes.VoiceInvalidAudioFile, "Uploaded file does not have a valid RIFF/WAVE (.wav) header.");
        }

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voicesms/upload");
        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var form = new MultipartFormDataContent
                {
                    { new StringContent(_options.Username!), "username" },
                    { new StringContent(_options.Password!), "password" }
                };
                var fileContent = new ByteArrayContent(wavBytes);
                fileContent.Headers.ContentType = new MediaTypeHeaderValue("audio/wav");
                form.Add(fileContent, "dosya", safeName);
                var req = new HttpRequestMessage(HttpMethod.Post, uri) { Content = form };
                req.Headers.ExpectContinue = false;
                return Task.FromResult(req);
            },
            service: "VOICE",
            apiVersion: "V1",
            endpointName: "voicesms/upload",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            cancellationToken: cancellationToken);

        return ParseLegacyResponse(raw, "voicesms/upload");
    }

    public async Task<string> ListAudioFilesAsync(DateTimeOffset? startDate = null, DateTimeOffset? stopDate = null, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        if (startDate.HasValue && stopDate.HasValue)
        {
            TimezoneHelper.ValidateDateRange(startDate.Value, stopDate.Value);
        }

        var fields = new Dictionary<string, string>
        {
            ["usercode"] = _options.Username!,
            ["password"] = _options.Password!
        };
        if (startDate.HasValue)
        {
            fields["startdate"] = TimezoneHelper.FormatLegacyDdMmYyyyHhMm(startDate.Value);
        }

        if (stopDate.HasValue)
        {
            fields["stopdate"] = TimezoneHelper.FormatLegacyDdMmYyyyHhMm(stopDate.Value);
        }

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voicesms/uploadlist");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(fields) }),
            service: "VOICE",
            apiVersion: "V1",
            endpointName: "voicesms/uploadlist",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        CheckLegacyError(raw, "voicesms/uploadlist");
        return raw.Body;
    }

    public async Task<VoiceMessageOperationResult> StartVoiceMessageAsync(VoiceMessageStartRequest request, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        ArgumentNullException.ThrowIfNull(request);

        var hasText = !string.IsNullOrWhiteSpace(request.Text);
        var hasAudio = !string.IsNullOrWhiteSpace(request.AudioId);
        if (!hasText && !hasAudio)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Either Text (TTS) or AudioId must be provided.");
        }

        if (request.Recipients is null || request.Recipients.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "At least one recipient phone number is required.");
        }

        if (request.StartDate.HasValue && request.StopDate.HasValue)
        {
            TimezoneHelper.ValidateDateRange(request.StartDate.Value, request.StopDate.Value);
        }

        var normalizedRecipients = request.Recipients
            .Select(r => PhoneNumberNormalizer.Normalize(r, PhoneNumberFormatMode.LegacyTurkeyTenDigit))
            .ToList();

        var sb = new StringBuilder();
        sb.Append("<?xml version=\"1.0\" encoding=\"UTF-8\"?><mainbody><header>");
        sb.Append(CultureInfo.InvariantCulture, $"<usercode>{SecurityElement.Escape(_options.Username)}</usercode>");
        sb.Append(CultureInfo.InvariantCulture, $"<password>{SecurityElement.Escape(_options.Password)}</password>");
        if (request.CaptureKeyPress)
        {
            sb.Append("<key>1</key>");
        }

        if (request.StartDate.HasValue)
        {
            var tr = TimezoneHelper.ToTurkeyTime(request.StartDate.Value);
            sb.Append(CultureInfo.InvariantCulture, $"<startdate>{tr:ddMMyyyy}</startdate><starttime>{tr:HHmm}</starttime>");
        }

        if (request.StopDate.HasValue)
        {
            var tr = TimezoneHelper.ToTurkeyTime(request.StopDate.Value);
            sb.Append(CultureInfo.InvariantCulture, $"<stopdate>{tr:ddMMyyyy}</stopdate><stoptime>{tr:HHmm}</stoptime>");
        }

        sb.Append("</header><body>");
        if (hasText)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<text>{SecurityElement.Escape(request.Text!.Trim())}</text>");
        }
        else
        {
            sb.Append(CultureInfo.InvariantCulture, $"<audioid>{SecurityElement.Escape(request.AudioId!.Trim())}</audioid>");
        }

        foreach (var no in normalizedRecipients)
        {
            sb.Append(CultureInfo.InvariantCulture, $"<no>{no}</no>");
        }

        sb.Append("</body></mainbody>");
        var xml = sb.ToString();

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voicesms/send");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(xml, Encoding.UTF8, "application/xml") }),
            service: "VOICE",
            apiVersion: "V1",
            endpointName: "voicesms/send",
            safetyClass: EndpointSafetyClass.NonIdempotentPaid,
            cancellationToken: cancellationToken);

        return ParseLegacyResponse(raw, "voicesms/send");
    }

    public async Task<string> CancelVoiceMessageAsync(string bulkId, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        if (string.IsNullOrWhiteSpace(bulkId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "BulkId is required to cancel a voice message job.");
        }

        var fields = new Dictionary<string, string>
        {
            ["usercode"] = _options.Username!,
            ["password"] = _options.Password!,
            ["bulkid"] = bulkId.Trim()
        };

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voicesms/edit");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(fields) }),
            service: "VOICE",
            apiVersion: "V1",
            endpointName: "voicesms/edit",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            cancellationToken: cancellationToken);

        CheckLegacyError(raw, "voicesms/edit");
        return raw.Body;
    }

    public async Task<string> GetReportAsync(string bulkId, bool includeKeyPress = true, int type = 0, int status = 0, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        if (string.IsNullOrWhiteSpace(bulkId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "BulkId is required for voice message report.");
        }

        var fields = new Dictionary<string, string>
        {
            ["usercode"] = _options.Username!,
            ["password"] = _options.Password!,
            ["bulkid"] = bulkId.Trim(),
            ["type"] = type.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["status"] = status.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["tus"] = includeKeyPress ? "1" : "0"
        };

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voicesms/report");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(fields) }),
            service: "VOICE",
            apiVersion: "V1",
            endpointName: "voicesms/report",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        CheckLegacyError(raw, "voicesms/report");
        return raw.Body;
    }

    private void EnsureCredentials()
    {
        if (string.IsNullOrWhiteSpace(_options.Username) || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "Username and Password are required for NetGSM Voice Message API.");
        }
    }

    private static string SanitizeWavFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new NetGsmException(NetGsmErrorCodes.VoiceInvalidAudioFile, "File name is required.");
        }

        if (fileName.Contains("..", StringComparison.Ordinal) || fileName.Contains('/') || fileName.Contains('\\'))
        {
            throw new NetGsmException(NetGsmErrorCodes.FileUnsafeBlocked, "Path traversal characters are forbidden in audio file names.");
        }

        var ext = Path.GetExtension(fileName);
        if (!ext.Equals(".wav", StringComparison.OrdinalIgnoreCase))
        {
            throw new NetGsmException(NetGsmErrorCodes.VoiceInvalidAudioFile, "Only .wav audio files are supported by NetGSM Voice Message API.");
        }

        return Path.GetFileName(fileName);
    }

    private static VoiceMessageOperationResult ParseLegacyResponse(NetGsmRawResponse raw, string endpoint)
    {
        CheckLegacyError(raw, endpoint);
        var trimmed = raw.Body.Trim();
        var parts = trimmed.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var code = parts.Length > 0 ? parts[0] : trimmed;
        var id = parts.Length > 1 ? parts[1] : trimmed;
        return new VoiceMessageOperationResult(code, id, trimmed);
    }

    private static void CheckLegacyError(NetGsmRawResponse raw, string endpoint)
    {
        var trimmed = raw.Body.Trim();
        if (trimmed is "10" or "20" or "30" or "40" or "60" or "70")
        {
            throw ProviderErrorMapper.Map("VOICE", "V1", endpoint, raw.StatusCode, trimmed, null, raw.ProviderRequestId, raw.CorrelationId);
        }
    }
}

using System.Globalization;
using System.Net.Http.Headers;
using System.Security;
using System.Text;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Fax;

public sealed record FaxOperationResult(string ReferenceOrJobId, string RawResponse);

public sealed record IncomingFaxEntry(string SenderNumber, string Date, string Status, string DocumentUrl);

public interface IFaxClient
{
    Task<FaxOperationResult> UploadDocumentAsync(string fileName, byte[] fileBytes, string referenceId, CancellationToken cancellationToken = default);

    Task<FaxOperationResult> SendFaxAsync(string referenceId, IEnumerable<string> recipients, DateTimeOffset? startDate = null, DateTimeOffset? stopDate = null, CancellationToken cancellationToken = default);

    Task<string> GetFaxReportAsync(string bulkId, int type = 0, int? status = null, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<IncomingFaxEntry>> GetIncomingFaxesAsync(DateTimeOffset startDate, DateTimeOffset stopDate, CancellationToken cancellationToken = default);
}

public sealed class FaxClient : IFaxClient
{
    public const int MaxFaxFileBytes = 8 * 1024 * 1024;

    private static readonly HashSet<string> AllowedExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".jpeg", ".jpg", ".png", ".gif", ".pdf", ".doc", ".docx", ".xls", ".xlsx"
    };

    private readonly NetGsmHttpExecutor _http;
    private readonly NetGsmOptions _options;

    public FaxClient(NetGsmHttpExecutor http, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public async Task<FaxOperationResult> UploadDocumentAsync(string fileName, byte[] fileBytes, string referenceId, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        ArgumentNullException.ThrowIfNull(fileBytes);
        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "ReferenceId is required for fax document upload.");
        }

        var safeName = ValidateFaxFileName(fileName);
        if (fileBytes.Length == 0 || fileBytes.Length > MaxFaxFileBytes)
        {
            throw new NetGsmException(NetGsmErrorCodes.FaxInvalidFile, $"Fax file size must be between 1 byte and {MaxFaxFileBytes} bytes (8 MB).");
        }

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "fax/send");
        var raw = await _http.ExecuteAsync(
            _ =>
            {
                var form = new MultipartFormDataContent
                {
                    { new StringContent(_options.Username!), "username" },
                    { new StringContent(_options.Password!), "password" },
                    { new StringContent(referenceId.Trim()), "refid" },
                    { new StringContent("1"), "parametre" }
                };
                var content = new ByteArrayContent(fileBytes);
                content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
                form.Add(content, "file", safeName);
                var req = new HttpRequestMessage(HttpMethod.Post, uri) { Content = form };
                req.Headers.ExpectContinue = false;
                return Task.FromResult(req);
            },
            service: "FAX",
            apiVersion: "V1",
            endpointName: "fax/send#upload",
            safetyClass: EndpointSafetyClass.IdempotentWrite,
            cancellationToken: cancellationToken);

        CheckFaxError(raw, "fax/send");
        return new FaxOperationResult(referenceId.Trim(), raw.Body.Trim());
    }

    public async Task<FaxOperationResult> SendFaxAsync(
        string referenceId,
        IEnumerable<string> recipients,
        DateTimeOffset? startDate = null,
        DateTimeOffset? stopDate = null,
        CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        ArgumentNullException.ThrowIfNull(recipients);
        if (string.IsNullOrWhiteSpace(referenceId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "ReferenceId from uploaded fax document is required.");
        }

        var normalized = recipients.Select(r => PhoneNumberNormalizer.Normalize(r, PhoneNumberFormatMode.LegacyTurkeyTenDigit)).Distinct().ToList();
        if (normalized.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "At least one fax recipient number is required.");
        }

        if (startDate.HasValue && stopDate.HasValue)
        {
            TimezoneHelper.ValidateDateRange(startDate.Value, stopDate.Value);
        }

        var fields = new Dictionary<string, string>
        {
            ["username"] = _options.Username!,
            ["password"] = _options.Password!,
            ["refid"] = referenceId.Trim(),
            ["telefon"] = string.Join(',', normalized),
            ["parametre"] = "2"
        };

        if (startDate.HasValue)
        {
            fields["startdate"] = TimezoneHelper.FormatLegacyDdMmYyyyHhMm(startDate.Value);
        }

        if (stopDate.HasValue)
        {
            fields["stopdate"] = TimezoneHelper.FormatLegacyDdMmYyyyHhMm(stopDate.Value);
        }

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "fax/send");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(fields) }),
            service: "FAX",
            apiVersion: "V1",
            endpointName: "fax/send#dispatch",
            safetyClass: EndpointSafetyClass.NonIdempotentPaid,
            cancellationToken: cancellationToken);

        CheckFaxError(raw, "fax/send");
        return new FaxOperationResult(raw.Body.Trim(), raw.Body.Trim());
    }

    public async Task<string> GetFaxReportAsync(string bulkId, int type = 0, int? status = null, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        if (string.IsNullOrWhiteSpace(bulkId))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "BulkId is required for fax report.");
        }

        var fields = new Dictionary<string, string>
        {
            ["usercode"] = _options.Username!,
            ["password"] = _options.Password!,
            ["bulkid"] = bulkId.Trim(),
            ["type"] = type.ToString(CultureInfo.InvariantCulture)
        };
        if (status.HasValue)
        {
            fields["status"] = status.Value.ToString(CultureInfo.InvariantCulture);
        }

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "fax/report");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new FormUrlEncodedContent(fields) }),
            service: "FAX",
            apiVersion: "V1",
            endpointName: "fax/report",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        CheckFaxError(raw, "fax/report");
        return raw.Body.Trim();
    }

    public async Task<IReadOnlyList<IncomingFaxEntry>> GetIncomingFaxesAsync(DateTimeOffset startDate, DateTimeOffset stopDate, CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        TimezoneHelper.ValidateDateRange(startDate, stopDate);

        var xml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <mainbody>
              <header>
                <company>Netgsm</company>
                <usercode>{SecurityElement.Escape(_options.Username)}</usercode>
                <password>{SecurityElement.Escape(_options.Password)}</password>
                <startdate>{TimezoneHelper.FormatLegacyDdMmYyyyHhMm(startDate)}</startdate>
                <stopdate>{TimezoneHelper.FormatLegacyDdMmYyyyHhMm(stopDate)}</stopdate>
                <type>1</type>
              </header>
            </mainbody>
            """;

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "fax/receive");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(xml, Encoding.UTF8, "application/xml") }),
            service: "FAX",
            apiVersion: "V1",
            endpointName: "fax/receive",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        CheckFaxError(raw, "fax/receive");

        var entries = new List<IncomingFaxEntry>();
        foreach (var line in raw.Body.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var cols = line.Split('|').Select(c => c.Trim()).ToArray();
            if (cols.Length >= 5)
            {
                entries.Add(new IncomingFaxEntry(cols[0], cols[1], cols[3], cols[4]));
            }
        }

        return entries;
    }

    private void EnsureCredentials()
    {
        if (string.IsNullOrWhiteSpace(_options.Username) || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "Username and Password are required for NetGSM Fax API.");
        }
    }

    private static string ValidateFaxFileName(string fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new NetGsmException(NetGsmErrorCodes.FaxInvalidFile, "Fax file name is required.");
        }

        if (fileName.Contains("..", StringComparison.Ordinal) || fileName.Contains('/') || fileName.Contains('\\'))
        {
            throw new NetGsmException(NetGsmErrorCodes.FileUnsafeBlocked, "Path traversal characters are forbidden in fax file names.");
        }

        var ext = Path.GetExtension(fileName);
        if (!AllowedExtensions.Contains(ext))
        {
            throw new NetGsmException(NetGsmErrorCodes.FaxInvalidFile, $"Unsupported fax file extension '{ext}'. Allowed: .jpeg, .jpg, .png, .gif, .pdf, .doc, .docx, .xls, .xlsx.");
        }

        return Path.GetFileName(fileName);
    }

    private static void CheckFaxError(NetGsmRawResponse raw, string endpoint)
    {
        var trimmed = raw.Body.Trim();
        if (trimmed is "10" or "20" or "30" or "40" or "50" or "60" or "70" or "80" or "90" or "100")
        {
            throw ProviderErrorMapper.Map("FAX", "V1", endpoint, raw.StatusCode, trimmed, null, raw.ProviderRequestId, raw.CorrelationId);
        }
    }
}

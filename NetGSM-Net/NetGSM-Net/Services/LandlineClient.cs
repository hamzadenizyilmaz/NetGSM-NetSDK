using System.Security;
using System.Text;
using Microsoft.Extensions.Options;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Http;

namespace NetGSM.Sdk.Landline;

public enum CallDirectionFilter
{
    Incoming = 1,
    Outgoing = 2,
    Missed = 3,
    All = 4
}

public sealed record LandlineCallDetail(
    string Caller,
    string Called,
    string Date,
    string Duration,
    string CallStatus);

public sealed record VoicemailEntry(
    string AudioId,
    string Sender,
    string Date,
    string Duration,
    string FileUrl);

public interface ILandlineClient
{
    Task<IReadOnlyList<LandlineCallDetail>> GetCallDetailsAsync(
        DateTimeOffset? date = null,
        CallDirectionFilter direction = CallDirectionFilter.All,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<VoicemailEntry>> GetVoicemailMessagesAsync(
        DateTimeOffset startDate,
        DateTimeOffset stopDate,
        CancellationToken cancellationToken = default);
}

public sealed class LandlineClient : ILandlineClient
{
    private readonly NetGsmHttpExecutor _http;
    private readonly NetGsmOptions _options;

    public LandlineClient(NetGsmHttpExecutor http, IOptions<NetGsmOptions> options)
    {
        _http = http ?? throw new ArgumentNullException(nameof(http));
        _options = (options ?? throw new ArgumentNullException(nameof(options))).Value;
    }

    public async Task<IReadOnlyList<LandlineCallDetail>> GetCallDetailsAsync(
        DateTimeOffset? date = null,
        CallDirectionFilter direction = CallDirectionFilter.All,
        CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        if (!Enum.IsDefined(direction))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Invalid CallDirectionFilter: {direction}");
        }

        var dateText = date.HasValue ? TimezoneHelper.FormatLegacyDdMmYyyyHhMm(date.Value) : string.Empty;
        var xml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <mainbody>
              <header>
                <usercode>{SecurityElement.Escape(_options.Username)}</usercode>
                <password>{SecurityElement.Escape(_options.Password)}</password>
                <date>{dateText}</date>
                <direction>{(int)direction}</direction>
                <view>1</view>
              </header>
            </mainbody>
            """;

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voice/report");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(xml, Encoding.UTF8, "application/xml") }),
            service: "LANDLINE",
            apiVersion: "V1",
            endpointName: "voice/report",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        var trimmed = raw.Body.Trim();
        if (trimmed is "30" or "60" or "70")
        {
            if (trimmed == "60")
            {
                return [];
            }

            throw ProviderErrorMapper.Map("LANDLINE", "V1", "voice/report", raw.StatusCode, trimmed, null, raw.ProviderRequestId, raw.CorrelationId);
        }

        var doc = SafeXmlHelper.ParseSafe(trimmed);
        return doc.Descendants("entry").Select(e => new LandlineCallDetail(
            Caller: e.Element("caller")?.Value ?? string.Empty,
            Called: e.Element("called")?.Value ?? string.Empty,
            Date: e.Element("date")?.Value ?? string.Empty,
            Duration: e.Element("duration")?.Value ?? string.Empty,
            CallStatus: e.Element("call_status")?.Value ?? string.Empty)).ToList();
    }

    public async Task<IReadOnlyList<VoicemailEntry>> GetVoicemailMessagesAsync(
        DateTimeOffset startDate,
        DateTimeOffset stopDate,
        CancellationToken cancellationToken = default)
    {
        EnsureCredentials();
        TimezoneHelper.ValidateDateRange(startDate, stopDate);

        var xml = $"""
            <?xml version="1.0" encoding="UTF-8"?>
            <mainbody>
              <header>
                <usercode>{SecurityElement.Escape(_options.Username)}</usercode>
                <password>{SecurityElement.Escape(_options.Password)}</password>
                <startdate>{TimezoneHelper.FormatLegacyDdMmYyyyHhMm(startDate)}</startdate>
                <stopdate>{TimezoneHelper.FormatLegacyDdMmYyyyHhMm(stopDate)}</stopdate>
              </header>
            </mainbody>
            """;

        var uri = new Uri(_options.ResolveLegacyApiBaseUri(), "voicesms/receive");
        var raw = await _http.ExecuteAsync(
            _ => Task.FromResult(new HttpRequestMessage(HttpMethod.Post, uri) { Content = new StringContent(xml, Encoding.UTF8, "application/xml") }),
            service: "LANDLINE",
            apiVersion: "V1",
            endpointName: "voicesms/receive",
            safetyClass: EndpointSafetyClass.SafeRead,
            cancellationToken: cancellationToken);

        var trimmed = raw.Body.Trim();
        if (trimmed is "30" or "60" or "70")
        {
            if (trimmed == "60")
            {
                return [];
            }

            throw ProviderErrorMapper.Map("LANDLINE", "V1", "voicesms/receive", raw.StatusCode, trimmed, null, raw.ProviderRequestId, raw.CorrelationId);
        }

        var doc = SafeXmlHelper.ParseSafe(trimmed);
        return doc.Descendants("entry").Select(e => new VoicemailEntry(
            AudioId: e.Element("audioid")?.Value ?? string.Empty,
            Sender: e.Element("sender")?.Value?.Trim('"') ?? string.Empty,
            Date: e.Element("date")?.Value ?? string.Empty,
            Duration: e.Element("duration")?.Value ?? string.Empty,
            FileUrl: e.Element("file")?.Value ?? string.Empty)).ToList();
    }

    private void EnsureCredentials()
    {
        if (string.IsNullOrWhiteSpace(_options.Username) || string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new NetGsmException(NetGsmErrorCodes.CfgMissing, "Username and Password are required for NetGSM Landline API.");
        }
    }
}

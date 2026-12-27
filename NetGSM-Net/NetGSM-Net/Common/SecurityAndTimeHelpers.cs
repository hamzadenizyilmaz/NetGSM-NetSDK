using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using NetGSM.Sdk.Errors;

namespace NetGSM.Sdk.Common;

public static class MaskingHelper
{
    public static string MaskPhoneNumber(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
        {
            return "[EMPTY]";
        }

        var trimmed = phone.Trim();
        if (trimmed.Length <= 4)
        {
            return "****";
        }

        var prefixLen = trimmed.StartsWith("+90", StringComparison.Ordinal) ? 4 : 2;
        if (trimmed.Length <= prefixLen + 2)
        {
            return trimmed[..2] + "****";
        }

        return trimmed[..prefixLen] + new string('*', trimmed.Length - prefixLen - 2) + trimmed[^2..];
    }

    public static string MaskAccountId(string? accountId)
    {
        if (string.IsNullOrWhiteSpace(accountId))
        {
            return "[NONE]";
        }

        var trimmed = accountId.Trim();
        if (trimmed.Length <= 4)
        {
            return "****";
        }

        return trimmed[..2] + new string('*', Math.Min(6, trimmed.Length - 4)) + trimmed[^2..];
    }

    public static string RedactSecret(string? _) => "[REDACTED]";

    public static string SanitizeForLog(string? input, int maxLength = 200)
    {
        if (string.IsNullOrEmpty(input))
        {
            return string.Empty;
        }

        var cleaned = input
            .Replace("\r", " ", StringComparison.Ordinal)
            .Replace("\n", " ", StringComparison.Ordinal)
            .Replace("\t", " ", StringComparison.Ordinal)
            .Trim();

        return cleaned.Length <= maxLength ? cleaned : cleaned[..maxLength] + "...";
    }
}

public static class TimezoneHelper
{
    private static readonly TimeZoneInfo TurkeyZone = ResolveTurkeyTimeZone();

    public static TimeZoneInfo TurkeyTimeZone => TurkeyZone;

    public static DateTimeOffset ToTurkeyTime(DateTimeOffset timestamp)
        => TimeZoneInfo.ConvertTime(timestamp, TurkeyZone);

    public static string FormatIso8601Turkey(DateTimeOffset timestamp)
        => ToTurkeyTime(timestamp).ToString("yyyy-MM-dd'T'HH:mm:sszzz", CultureInfo.InvariantCulture);

    public static string FormatLegacyDdMmYyyyHhMm(DateTimeOffset timestamp)
        => ToTurkeyTime(timestamp).ToString("ddMMyyyyHHmm", CultureInfo.InvariantCulture);

    public static string FormatIysConsentDate(DateTimeOffset timestamp)
        => ToTurkeyTime(timestamp).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

    public static void ValidateDateRange(DateTimeOffset start, DateTimeOffset stop, TimeSpan? maxSpan = null)
    {
        if (start > stop)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDateRange, "Start date must be earlier than or equal to stop date.");
        }

        if (maxSpan.HasValue && (stop - start) > maxSpan.Value)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDateRange, $"Date range cannot exceed {maxSpan.Value.TotalDays:0} days.");
        }
    }

    private static TimeZoneInfo ResolveTurkeyTimeZone()
    {
        foreach (var id in new[] { "Turkey Standard Time", "Europe/Istanbul" })
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        return TimeZoneInfo.CreateCustomTimeZone("TRT", TimeSpan.FromHours(3), "Turkey Time", "Turkey Standard Time");
    }
}

public static class SafeXmlHelper
{
    private static readonly XmlReaderSettings SecureSettings = new()
    {
        DtdProcessing = DtdProcessing.Prohibit,
        XmlResolver = null,
        MaxCharactersInDocument = 10 * 1024 * 1024,
        MaxCharactersFromEntities = 1024,
        IgnoreComments = true,
        IgnoreProcessingInstructions = true
    };

    public static XDocument ParseSafe(string xmlContent)
    {
        if (string.IsNullOrWhiteSpace(xmlContent))
        {
            throw new NetGsmException(NetGsmErrorCodes.SerXmlParseError, "XML content is empty.");
        }

        try
        {
            using var stringReader = new StringReader(xmlContent);
            using var xmlReader = XmlReader.Create(stringReader, SecureSettings);
            return XDocument.Load(xmlReader);
        }
        catch (Exception ex) when (ex is XmlException or InvalidOperationException)
        {
            throw new NetGsmException(NetGsmErrorCodes.SerXmlParseError, "Failed to parse XML payload safely.", innerException: ex);
        }
    }
}

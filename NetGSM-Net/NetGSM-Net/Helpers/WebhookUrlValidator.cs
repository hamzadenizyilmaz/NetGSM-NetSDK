using System.Net;
using System.Net.Sockets;
using NetGSM.Sdk.Errors;

namespace NetGSM.Sdk.Http;

public static class WebhookUrlValidator
{
    public const int MaxUrlLength = 1024;

    public const int MaxHeaderLength = 500;

    public static async Task<Uri> ValidateAsync(
        string? rawUrl,
        bool resolveDns = true,
        bool requireHttps = false,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(rawUrl))
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook URL is required.");
        }

        var trimmed = rawUrl.Trim();
        if (trimmed.Length > MaxUrlLength)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, $"Webhook URL cannot exceed {MaxUrlLength} characters.");
        }

        if (!Uri.TryCreate(trimmed, UriKind.Absolute, out var uri))
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook URL must be a valid absolute URI.");
        }

        if (requireHttps && uri.Scheme != Uri.UriSchemeHttps)
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook URL must use HTTPS.");
        }

        if (uri.Scheme != Uri.UriSchemeHttps && uri.Scheme != Uri.UriSchemeHttp)
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook URL must use HTTP or HTTPS scheme.");
        }

        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook URL must not contain embedded userinfo credentials.");
        }

        if (uri.Port is < 1 or > 65535)
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook URL port must be between 1 and 65535.");
        }

        var host = uri.DnsSafeHost.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(host) ||
            host == "localhost" ||
            host.EndsWith(".localhost", StringComparison.Ordinal) ||
            host.EndsWith(".local", StringComparison.Ordinal) ||
            host.EndsWith(".internal", StringComparison.Ordinal) ||
            host == "metadata.google.internal")
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Localhost and internal domain names are forbidden for webhook URLs.");
        }

        if (IPAddress.TryParse(host, out var literalIp))
        {
            if (IsPrivateOrReserved(literalIp))
            {
                throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Private, loopback, link-local, or reserved IP addresses are forbidden.");
            }

            return uri;
        }

        if (resolveDns)
        {
            try
            {
                var addresses = await Dns.GetHostAddressesAsync(host, cancellationToken);
                if (addresses.Length == 0 || addresses.Any(IsPrivateOrReserved))
                {
                    throw new NetGsmException(NetGsmErrorCodes.WebhookUnsafeUrl, "Webhook host resolves to a disallowed internal/private IP address.");
                }
            }
            catch (SocketException ex)
            {
                throw new NetGsmException(NetGsmErrorCodes.HttpDnsError, $"Could not resolve webhook host '{host}'.", innerException: ex);
            }
        }

        return uri;
    }

    public static string? ValidateCustomHeader(string? header)
    {
        if (string.IsNullOrWhiteSpace(header))
        {
            return null;
        }

        var trimmed = header.Trim();
        if (trimmed.Length > MaxHeaderLength)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, $"Webhook header cannot exceed {MaxHeaderLength} characters.");
        }

        foreach (var ch in trimmed)
        {
            if (ch < 0x20 || ch > 0x7E)
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidDataFormat, "Webhook header must contain printable ASCII characters only without line breaks.");
            }
        }

        var colonIndex = trimmed.IndexOf(':');
        if (colonIndex <= 0 || colonIndex == trimmed.Length - 1)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDataFormat, "Webhook header must follow 'Name: value' format.");
        }

        var name = trimmed[..colonIndex].Trim();
        var value = trimmed[(colonIndex + 1)..].Trim();

        if (string.IsNullOrEmpty(name) || string.IsNullOrEmpty(value))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDataFormat, "Webhook header name and value cannot be empty.");
        }

        if (value.Contains(',', StringComparison.Ordinal) || value.Contains(':', StringComparison.Ordinal))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidDataFormat, "NetGSM webhook header value cannot contain ',' or ':'.");
        }

        return $"{name}: {value}";
    }

    public static bool IsPrivateOrReserved(IPAddress ip)
    {
        if (ip.IsIPv4MappedToIPv6)
        {
            ip = ip.MapToIPv4();
        }

        if (IPAddress.IsLoopback(ip) || ip.Equals(IPAddress.Any) || ip.Equals(IPAddress.IPv6Any) || ip.Equals(IPAddress.None))
        {
            return true;
        }

        var bytes = ip.GetAddressBytes();
        if (ip.AddressFamily == AddressFamily.InterNetwork && bytes.Length == 4)
        {
            return bytes[0] switch
            {
                0 => true,
                10 => true,
                100 when bytes[1] is >= 64 and <= 127 => true,
                127 => true,
                169 when bytes[1] == 254 => true,
                172 when bytes[1] is >= 16 and <= 31 => true,
                192 when bytes[1] == 168 => true,
                192 when bytes[1] == 0 && bytes[2] == 0 => true,
                198 when bytes[1] is 18 or 19 => true,
                >= 224 => true,
                _ => false
            };
        }

        if (ip.AddressFamily == AddressFamily.InterNetworkV6 && bytes.Length == 16)
        {
            if (ip.IsIPv6LinkLocal || ip.IsIPv6SiteLocal || ip.IsIPv6Multicast || ip.IsIPv6Teredo)
            {
                return true;
            }

            if ((bytes[0] & 0xFE) == 0xFC)
            {
                return true;
            }
        }

        return false;
    }
}

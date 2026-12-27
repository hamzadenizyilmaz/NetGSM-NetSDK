using System.Text.RegularExpressions;
using NetGSM.Sdk.Errors;

namespace NetGSM.Sdk.Common;

public enum PhoneNumberFormatMode
{
    E164Any = 0,

    TurkeyGsmE164Only = 1,

    LegacyTurkeyTenDigit = 2
}

public static partial class PhoneNumberNormalizer
{
    [GeneratedRegex(@"^\+905\d{9}$", RegexOptions.CultureInvariant)]
    private static partial Regex TrGsmE164Regex();

    [GeneratedRegex(@"^\+90[1-9]\d{9}$", RegexOptions.CultureInvariant)]
    private static partial Regex TrAnyE164Regex();

    [GeneratedRegex(@"^\+[1-9]\d{8,14}$", RegexOptions.CultureInvariant)]
    private static partial Regex IntlE164Regex();

    [GeneratedRegex(@"^[1-9]\d{9}$", RegexOptions.CultureInvariant)]
    private static partial Regex TrTenDigitRegex();

    public static string Normalize(string? rawPhoneNumber, PhoneNumberFormatMode mode = PhoneNumberFormatMode.E164Any)
    {
        if (string.IsNullOrWhiteSpace(rawPhoneNumber))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Phone number cannot be null or empty.");
        }

        foreach (var ch in rawPhoneNumber)
        {
            if (char.IsControl(ch) || ch is '\u200B' or '\u200C' or '\u200D' or '\uFEFF')
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Phone number contains disallowed control or invisible characters.");
            }
        }

        var trimmed = rawPhoneNumber.Trim();

        foreach (var ch in trimmed)
        {
            if (!char.IsAsciiDigit(ch) && ch is not ('+' or ' ' or '-' or '(' or ')'))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Phone number contains invalid characters.");
            }
        }

        var hasLeadingPlus = trimmed.StartsWith('+');
        if (trimmed.IndexOf('+', 1) >= 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Phone number cannot contain '+' outside the leading position.");
        }

        var digits = new string(trimmed.Where(char.IsAsciiDigit).ToArray());
        if (digits.Length < 9 || digits.Length > 15)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Phone number digit length must be between 9 and 15.");
        }

        string e164;
        if (hasLeadingPlus)
        {
            if (digits.StartsWith("00", StringComparison.Ordinal))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidCountryCode, "E.164 phone numbers must not include '00' after '+'.");
            }

            e164 = "+" + digits;
        }
        else if (digits.StartsWith("00", StringComparison.Ordinal))
        {
            e164 = "+" + digits[2..];
        }
        else if (digits.Length == 12 && digits.StartsWith("90", StringComparison.Ordinal))
        {
            e164 = "+" + digits;
        }
        else if (digits.Length == 11 && digits.StartsWith('0'))
        {
            e164 = "+90" + digits[1..];
        }
        else if (digits.Length == 10 && digits[0] is >= '1' and <= '9')
        {
            e164 = "+90" + digits;
        }
        else
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Ambiguous or invalid phone number format. Provide E.164 format (+905XXXXXXXXX).");
        }

        if (e164.StartsWith("+90", StringComparison.Ordinal))
        {
            if (!TrAnyE164Regex().IsMatch(e164))
            {
                throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Turkish phone numbers must be +90 followed by 10 digits.");
            }
        }
        else if (!IntlE164Regex().IsMatch(e164))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidCountryCode, "International phone numbers must be valid E.164 (+[country][9-15 digits]).");
        }

        return mode switch
        {
            PhoneNumberFormatMode.E164Any => e164,
            PhoneNumberFormatMode.TurkeyGsmE164Only => ValidateTurkeyGsm(e164),
            PhoneNumberFormatMode.LegacyTurkeyTenDigit => ConvertToLegacyTurkeyTenDigit(e164),
            _ => throw new NetGsmException(NetGsmErrorCodes.ValInvalidParameter, $"Unsupported phone format mode: {mode}")
        };
    }

    public static bool TryNormalize(string? rawPhoneNumber, PhoneNumberFormatMode mode, out string normalized)
    {
        try
        {
            normalized = Normalize(rawPhoneNumber, mode);
            return true;
        }
        catch (NetGsmException)
        {
            normalized = string.Empty;
            return false;
        }
    }

    private static string ValidateTurkeyGsm(string e164)
    {
        if (!e164.StartsWith("+90", StringComparison.Ordinal))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidCountryCode, "Only Turkish GSM numbers (+905XXXXXXXXX) are permitted for this service.");
        }

        if (!TrGsmE164Regex().IsMatch(e164))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Turkish GSM number must match +905XXXXXXXXX.");
        }

        return e164;
    }

    private static string ConvertToLegacyTurkeyTenDigit(string e164)
    {
        if (!e164.StartsWith("+90", StringComparison.Ordinal))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidCountryCode, "Legacy NetGSM endpoint requires a Turkish 10-digit number.");
        }

        var ten = e164[3..];
        if (!TrTenDigitRegex().IsMatch(ten))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValInvalidPhoneNumber, "Invalid 10-digit Turkish number.");
        }

        return ten;
    }
}

using NetGSM.Sdk.Errors;

namespace NetGSM.Sdk.Common;

public enum SmsEncodingType
{
    Default = 0,

    Turkish = 1,

    Unicode = 2
}

public sealed record SmsLengthCalculation(
    SmsEncodingType Encoding,
    int EffectiveLength,
    int Parts,
    int MaxLimit,
    bool Fits,
    int Remaining,
    int RemainingUntilNextPart,
    bool ContainsUnicodeCharacters,
    bool AlphanumericSenderCostApplied);

public static class SmsLengthCalculator
{
    private const string Gsm7Basic =
        "@£$¥èéùìòÇ\nØø\rÅåΔ_ΦΓΛΩΠΨΣΘΞÆæßÉ !\"#¤%&'()*+,-./0123456789:;<=>?¡ABCDEFGHIJKLMNOPQRSTUVWXYZÄÖÑÜ§¿abcdefghijklmnopqrstuvwxyzäöñüà";

    private const string Gsm7Extended = "^{}\\[~]|€";

    private const string TurkishEscaped = "ğĞşŞıİç";

    private const int AlphanumericSenderOverhead = 5;
    private const int MaxPartsDefault = 6;

    public static SmsLengthCalculation Calculate(
        string? text,
        SmsEncodingType encoding = SmsEncodingType.Default,
        bool alphanumericSender = false)
    {
        if (!Enum.IsDefined(encoding))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEncodingError, $"Unsupported SMS encoding: {encoding}");
        }

        if (string.IsNullOrEmpty(text))
        {
            var emptyLimit = GetMaxLimit(encoding);
            var singleLimit = GetSinglePartLimit(encoding);
            return new SmsLengthCalculation(
                encoding,
                EffectiveLength: 0,
                Parts: 0,
                MaxLimit: emptyLimit,
                Fits: true,
                Remaining: emptyLimit - (alphanumericSender ? AlphanumericSenderOverhead : 0),
                RemainingUntilNextPart: singleLimit - (alphanumericSender ? AlphanumericSenderOverhead : 0),
                ContainsUnicodeCharacters: false,
                AlphanumericSenderCostApplied: alphanumericSender);
        }

        var containsUnicode = HasNonGsmCharacters(text, encoding);
        var effectiveEncoding = encoding;
        if (encoding == SmsEncodingType.Default && containsUnicode && text.Any(c => TurkishEscaped.Contains(c, StringComparison.Ordinal)) && !HasStrictUnicodeOnlyChars(text))
        {
        }

        int bodyUnits = MeasureUnits(text, effectiveEncoding);
        int senderUnits = alphanumericSender ? AlphanumericSenderOverhead : 0;
        int totalLength = bodyUnits + senderUnits;

        int singleLimitCap = GetSinglePartLimit(effectiveEncoding);
        int multiPartUnit = GetMultiPartUnit(effectiveEncoding);
        int maxLimit = GetMaxLimit(effectiveEncoding);

        int parts;
        int remainingUntilNext;
        bool fits = totalLength <= maxLimit;

        if (totalLength <= singleLimitCap)
        {
            parts = 1;
            remainingUntilNext = singleLimitCap - totalLength;
        }
        else
        {
            parts = (int)Math.Ceiling((double)totalLength / multiPartUnit);
            remainingUntilNext = fits ? (parts * multiPartUnit) - totalLength : 0;
        }

        int remaining = maxLimit - totalLength;

        return new SmsLengthCalculation(
            effectiveEncoding,
            EffectiveLength: totalLength,
            Parts: parts,
            MaxLimit: maxLimit,
            Fits: fits,
            Remaining: remaining,
            RemainingUntilNextPart: remainingUntilNext,
            ContainsUnicodeCharacters: containsUnicode,
            AlphanumericSenderCostApplied: alphanumericSender);
    }

    public static SmsEncodingType DetectOptimalEncoding(string? text)
    {
        if (string.IsNullOrEmpty(text))
        {
            return SmsEncodingType.Default;
        }

        if (HasStrictUnicodeOnlyChars(text))
        {
            return SmsEncodingType.Unicode;
        }

        if (text.Any(c => TurkishEscaped.Contains(c, StringComparison.Ordinal)))
        {
            return SmsEncodingType.Turkish;
        }

        return SmsEncodingType.Default;
    }

    public static int CalculateBatchTotalSegments(
        IEnumerable<string> messages,
        SmsEncodingType encoding = SmsEncodingType.Default,
        bool alphanumericSender = false)
    {
        ArgumentNullException.ThrowIfNull(messages);
        checked
        {
            int total = 0;
            foreach (var message in messages)
            {
                total += Calculate(message, encoding, alphanumericSender).Parts;
            }

            return total;
        }
    }

    private static int MeasureUnits(string text, SmsEncodingType encoding)
    {
        if (encoding == SmsEncodingType.Unicode)
        {
            return text.Length;
        }

        int count = 0;
        foreach (var ch in text)
        {
            if (Gsm7Extended.Contains(ch, StringComparison.Ordinal))
            {
                count += 2;
            }
            else if (encoding == SmsEncodingType.Turkish && TurkishEscaped.Contains(ch, StringComparison.Ordinal))
            {
                count += 2;
            }
            else
            {
                count += 1;
            }
        }

        return count;
    }

    private static bool HasNonGsmCharacters(string text, SmsEncodingType encoding)
    {
        foreach (var ch in text)
        {
            if (Gsm7Basic.Contains(ch, StringComparison.Ordinal) || Gsm7Extended.Contains(ch, StringComparison.Ordinal))
            {
                continue;
            }

            if (encoding == SmsEncodingType.Turkish && TurkishEscaped.Contains(ch, StringComparison.Ordinal))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static bool HasStrictUnicodeOnlyChars(string text)
    {
        foreach (var ch in text)
        {
            if (Gsm7Basic.Contains(ch, StringComparison.Ordinal) ||
                Gsm7Extended.Contains(ch, StringComparison.Ordinal) ||
                TurkishEscaped.Contains(ch, StringComparison.Ordinal))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static int GetSinglePartLimit(SmsEncodingType encoding) => encoding switch
    {
        SmsEncodingType.Default => 160,
        SmsEncodingType.Turkish => 155,
        SmsEncodingType.Unicode => 70,
        _ => 160
    };

    private static int GetMultiPartUnit(SmsEncodingType encoding) => encoding switch
    {
        SmsEncodingType.Default => 153,
        SmsEncodingType.Turkish => 148,
        SmsEncodingType.Unicode => 67,
        _ => 153
    };

    private static int GetMaxLimit(SmsEncodingType encoding) => encoding switch
    {
        SmsEncodingType.Default => 153 * MaxPartsDefault,
        SmsEncodingType.Turkish => 148 * MaxPartsDefault,
        SmsEncodingType.Unicode => 67 * MaxPartsDefault,
        _ => 918
    };
}

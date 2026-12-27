using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using NetGSM.Sdk.Errors;

namespace NetGSM.Sdk.Common;

public sealed class FlexibleDecimalJsonConverter : JsonConverter<decimal>
{
    private static readonly CultureInfo TurkishCulture = CultureInfo.GetCultureInfo("tr-TR");

    public override decimal Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Number)
        {
            return reader.GetDecimal();
        }

        if (reader.TokenType == JsonTokenType.String)
        {
            var raw = reader.GetString()?.Trim();
            if (string.IsNullOrEmpty(raw))
            {
                return 0m;
            }

            return ParseFlexibleDecimal(raw);
        }

        if (reader.TokenType == JsonTokenType.Null)
        {
            return 0m;
        }

        throw new NetGsmException(NetGsmErrorCodes.BalCostCalculationError, $"Unexpected JSON token '{reader.TokenType}' for decimal field.");
    }

    public override void Write(Utf8JsonWriter writer, decimal value, JsonSerializerOptions options)
        => writer.WriteNumberValue(value);

    public static decimal ParseFlexibleDecimal(string raw)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(raw);
        var trimmed = raw.Trim();

        var lastComma = trimmed.LastIndexOf(',');
        var lastDot = trimmed.LastIndexOf('.');

        if (lastComma > lastDot)
        {
            if (decimal.TryParse(trimmed, NumberStyles.Number, TurkishCulture, out var trValue))
            {
                return trValue;
            }
        }
        else if (lastDot > lastComma)
        {
            if (decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var invValue))
            {
                return invValue;
            }
        }
        else
        {
            if (decimal.TryParse(trimmed, NumberStyles.Number, CultureInfo.InvariantCulture, out var plainValue))
            {
                return plainValue;
            }
        }

        throw new NetGsmException(NetGsmErrorCodes.BalCostCalculationError, $"Unable to parse numeric value '{trimmed}'.");
    }
}

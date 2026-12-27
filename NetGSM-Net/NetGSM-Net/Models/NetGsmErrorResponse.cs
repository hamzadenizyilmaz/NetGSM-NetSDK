using System.Text.Json.Serialization;

namespace NetGSM.Sdk.Errors;

public sealed class NetGsmErrorDetail
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = NetGsmErrorCodes.SysUnexpected;

    [JsonPropertyName("message")]
    public string Message { get; init; } = string.Empty;

    [JsonPropertyName("category")]
    public string Category { get; init; } = "SYS";

    [JsonPropertyName("severity")]
    public string Severity { get; init; } = "ERROR";

    [JsonPropertyName("correlationId")]
    public string CorrelationId { get; init; } = string.Empty;

    [JsonPropertyName("providerRequestId")]
    public string? ProviderRequestId { get; init; }

    [JsonPropertyName("providerCode")]
    public string? ProviderCode { get; init; }

    [JsonPropertyName("retryable")]
    public bool Retryable { get; init; }

    [JsonPropertyName("timestamp")]
    public DateTimeOffset Timestamp { get; init; } = DateTimeOffset.UtcNow;

    [JsonPropertyName("validationErrors")]
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; init; }
}

public sealed class NetGsmErrorResponse
{
    [JsonPropertyName("success")]
    public bool Success { get; init; }

    [JsonPropertyName("error")]
    public NetGsmErrorDetail Error { get; init; } = new();
}

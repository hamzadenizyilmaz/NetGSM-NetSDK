using System.Net;

namespace NetGSM.Sdk.Errors;

public class NetGsmException : Exception
{
    public string ErrorCode { get; }

    public string Category { get; }

    public NetGsmErrorSeverity Severity { get; }

    public HttpStatusCode HttpStatusCode { get; }

    public string? ProviderCode { get; }

    public string? ProviderRequestId { get; }

    public string CorrelationId { get; }

    public bool Retryable { get; }

    public string UserMessageTr { get; }

    public string UserMessageEn { get; }

    public IReadOnlyDictionary<string, string[]>? ValidationErrors { get; }

    public NetGsmException(
        string errorCode,
        string? detailMessage = null,
        string? providerCode = null,
        string? providerRequestId = null,
        string? correlationId = null,
        HttpStatusCode? httpStatusOverride = null,
        bool? retryableOverride = null,
        IReadOnlyDictionary<string, string[]>? validationErrors = null,
        Exception? innerException = null)
        : base(BuildMessage(errorCode, detailMessage), innerException)
    {
        var def = NetGsmErrorCatalog.GetOrFallback(errorCode);
        ErrorCode = def.Code;
        Category = def.Category;
        Severity = def.Severity;
        HttpStatusCode = httpStatusOverride ?? (HttpStatusCode)def.HttpStatusCode;
        ProviderCode = providerCode;
        ProviderRequestId = providerRequestId;
        CorrelationId = string.IsNullOrWhiteSpace(correlationId) ? Guid.NewGuid().ToString("N") : correlationId;
        Retryable = retryableOverride ?? def.Retryable;
        UserMessageTr = def.MessageTr;
        UserMessageEn = def.MessageEn;
        ValidationErrors = validationErrors;
    }

    public NetGsmErrorResponse ToErrorResponse(bool english = false) => new()
    {
        Success = false,
        Error = new NetGsmErrorDetail
        {
            Code = ErrorCode,
            Message = english ? UserMessageEn : UserMessageTr,
            Category = Category,
            Severity = Severity.ToString().ToUpperInvariant(),
            CorrelationId = CorrelationId,
            ProviderRequestId = ProviderRequestId,
            ProviderCode = ProviderCode,
            Retryable = Retryable,
            Timestamp = DateTimeOffset.UtcNow,
            ValidationErrors = ValidationErrors
        }
    };

    private static string BuildMessage(string errorCode, string? detailMessage)
    {
        var def = NetGsmErrorCatalog.GetOrFallback(errorCode);
        return string.IsNullOrWhiteSpace(detailMessage)
            ? $"[{def.Code}] {def.MessageEn}"
            : $"[{def.Code}] {detailMessage}";
    }
}

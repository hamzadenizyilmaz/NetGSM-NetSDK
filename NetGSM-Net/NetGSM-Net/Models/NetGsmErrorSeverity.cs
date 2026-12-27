namespace NetGSM.Sdk.Errors;

public enum NetGsmErrorSeverity
{
    Info = 0,

    Warning = 1,

    Error = 2,

    Critical = 3
}

public sealed record NetGsmErrorDefinition(
    string Code,
    string Name,
    string Category,
    NetGsmErrorSeverity Severity,
    int HttpStatusCode,
    string MessageTr,
    string MessageEn,
    string TechnicalDescription,
    bool Retryable,
    string RetryConditions,
    string DuplicateRisk,
    string LogLevel,
    string ProviderApiVersion = "N/A",
    string ProviderErrorCode = "N/A",
    string ProviderEndpoint = "N/A",
    string OfficialReference = "https://api-docs.netgsm.com.tr/");

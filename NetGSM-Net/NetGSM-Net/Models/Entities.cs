using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;

namespace NetGSM.Panel.Data;

public sealed class PanelUser
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = "ReadOnlyUser";
    public bool IsActive { get; set; } = true;
    public int FailedLoginCount { get; set; }
    public DateTimeOffset? LockoutUntilUtc { get; set; }
    public int TokenVersion { get; set; } = 1;
    public string? AssignedAccountIdsCsv { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? LastLoginUtc { get; set; }
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

public sealed class NetGsmAccount
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = string.Empty;
    public NetGsmEnvironment Environment { get; set; } = NetGsmEnvironment.Sandbox;
    public bool AllowProductionOperations { get; set; }
    public string? ProtectedApiKey { get; set; }
    public string? ProtectedUsername { get; set; }
    public string? ProtectedPassword { get; set; }
    public string? ProtectedNetsippApiKey { get; set; }
    public string? NetsantralTenant { get; set; }
    public string? DefaultSender { get; set; }
    public int? DefaultIysBrandCode { get; set; }
    public string EnabledServicesCsv { get; set; } = "sms,otp,balance,webhooks";
    public string? CustomSmsBaseUrl { get; set; }
    public string? CustomAuthBaseUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public int DailySmsLimit { get; set; } = 1000;
    public int MonthlySmsLimit { get; set; } = 25000;
    public int MaxRecipientsPerBatch { get; set; } = 500;
    public decimal? LastKnownCreditBalance { get; set; }
    public DateTimeOffset? LastHealthCheckUtc { get; set; }
    public string LastHealthStatus { get; set; } = "Unknown";
    public string? LastErrorSummary { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

public sealed class OperationRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public Guid UserId { get; set; }
    public string Service { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string ApiVersion { get; set; } = "v3";
    public string IdempotencyKey { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string? ProviderJobId { get; set; }
    public OperationStatus Status { get; set; } = OperationStatus.Pending;
    public int RecipientCount { get; set; }
    public int AcceptedCount { get; set; }
    public int RejectedCount { get; set; }
    public int TotalSegments { get; set; }
    public decimal EstimatedUnits { get; set; }
    public bool IsPaidOperation { get; set; }
    public NetGsmEnvironment Environment { get; set; } = NetGsmEnvironment.Sandbox;
    public string MaskedTarget { get; set; } = string.Empty;
    public string? Summary { get; set; }
    public string? ErrorCode { get; set; }
    public string? ProviderCode { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}

public sealed class WebhookEventRecord
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid? AccountId { get; set; }
    public string Source { get; set; } = string.Empty;
    public string ExternalEventId { get; set; } = string.Empty;
    public string CorrelationId { get; set; } = string.Empty;
    public string? RelatedJobId { get; set; }
    public string PayloadJson { get; set; } = string.Empty;
    public string Status { get; set; } = "Received";
    public int Attempts { get; set; }
    public string? LastError { get; set; }
    public DateTimeOffset ReceivedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? ProcessedAtUtc { get; set; }
}

public sealed class AuditLogEntry
{
    public long Id { get; set; }
    public DateTimeOffset TimestampUtc { get; set; } = DateTimeOffset.UtcNow;
    public Guid? UserId { get; set; }
    public string Username { get; set; } = "system";
    public string Action { get; set; } = string.Empty;
    public string ResourceType { get; set; } = string.Empty;
    public string? ResourceId { get; set; }
    public Guid? AccountId { get; set; }
    public string? IpAddress { get; set; }
    public string CorrelationId { get; set; } = string.Empty;
    public bool Success { get; set; }
    public string? ErrorCode { get; set; }
    public string? DetailsMasked { get; set; }
}

public sealed class SystemSetting
{
    public string Key { get; set; } = string.Empty;
    public string Value { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    public string UpdatedBy { get; set; } = "system";
}

public sealed class LocalBlacklistEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public string PhoneNumber { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

public sealed class LocalTemplateEntry
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Channel { get; set; } = "SMS";
    public string Content { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}

using System.Collections.Concurrent;
using System.Diagnostics;
using Microsoft.Extensions.Options;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Sdk;
using NetGSM.Sdk.Auth;
using NetGSM.Sdk.Balance;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Fax;
using NetGSM.Sdk.Http;
using NetGSM.Sdk.Iys;
using NetGSM.Sdk.Landline;
using NetGSM.Sdk.Netsantral;
using NetGSM.Sdk.Otp;
using NetGSM.Sdk.Sms;
using NetGSM.Sdk.VoiceMessage;
using NetGSM.Sdk.Webhooks;
using NetGSM.Sdk.WhatsApp;

namespace NetGSM.Panel.Services;

public sealed class AuditService(PanelDatabase db)
{
    public async Task WriteAsync(
        Guid? userId,
        string username,
        string action,
        string resourceType,
        string? resourceId,
        Guid? accountId,
        string? ipAddress,
        string correlationId,
        bool success,
        string? errorCode = null,
        string? detailsMasked = null,
        CancellationToken cancellationToken = default)
    {
        await db.AuditLogs.InsertAsync(new AuditLogEntry
        {
            TimestampUtc = DateTimeOffset.UtcNow,
            UserId = userId,
            Username = MaskingHelper.SanitizeForLog(username, 64),
            Action = MaskingHelper.SanitizeForLog(action, 64),
            ResourceType = MaskingHelper.SanitizeForLog(resourceType, 64),
            ResourceId = MaskingHelper.SanitizeForLog(resourceId, 128),
            AccountId = accountId,
            IpAddress = MaskingHelper.SanitizeForLog(ipAddress, 64),
            CorrelationId = MaskingHelper.SanitizeForLog(correlationId, 64),
            Success = success,
            ErrorCode = errorCode,
            DetailsMasked = MaskingHelper.SanitizeForLog(detailsMasked, 500)
        }, cancellationToken);
    }
}

public sealed class NetGsmAccountClientFactory(
    IHttpClientFactory httpClientFactory,
    SecretProtector secretProtector,
    ILoggerFactory loggerFactory)
{
    private readonly ConcurrentDictionary<Guid, ITokenStore> _tokenStores = new();

    public INetGsmClient CreateForAccount(NetGsmAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);

        var options = new NetGsmOptions
        {
            Environment = account.Environment,
            AllowProductionOperations = account.AllowProductionOperations,
            ApiKey = secretProtector.Unprotect(account.ProtectedApiKey),
            Username = secretProtector.Unprotect(account.ProtectedUsername),
            Password = secretProtector.Unprotect(account.ProtectedPassword),
            NetsippApiKey = secretProtector.Unprotect(account.ProtectedNetsippApiKey),
            NetsantralTenant = account.NetsantralTenant,
            DefaultSender = account.DefaultSender,
            DefaultIysBrandCode = account.DefaultIysBrandCode,
            SmsV3BaseUrl = account.CustomSmsBaseUrl,
            AuthBaseUrl = account.CustomAuthBaseUrl
        };

        var optWrapper = Options.Create(options);
        var tokenStore = _tokenStores.GetOrAdd(account.Id, _ => new InMemoryTokenStore());
        var executor = new NetGsmHttpExecutor(httpClientFactory, optWrapper, loggerFactory.CreateLogger<NetGsmHttpExecutor>());
        var auth = new AuthenticationClient(executor, optWrapper, tokenStore, loggerFactory.CreateLogger<AuthenticationClient>());

        return new NetGsmClient(
            auth,
            new SmsClient(executor, auth, optWrapper),
            new OtpClient(executor, auth, optWrapper),
            new BalanceClient(executor, auth, optWrapper),
            new WebhookClient(executor, auth, optWrapper),
            new IysClient(executor, auth, optWrapper),
            new WhatsAppClient(executor, optWrapper),
            new VoiceMessageClient(executor, optWrapper),
            new FaxClient(executor, optWrapper),
            new LandlineClient(executor, optWrapper),
            new NetsantralClient(executor, optWrapper));
    }
}

public sealed class PaidOperationGuardrailService(PanelDatabase db)
{
    public async Task ValidateBeforePaidOperationAsync(
        NetGsmAccount account,
        string serviceKey,
        int recipientCount,
        int estimatedSegments,
        IEnumerable<string>? normalizedRecipients,
        bool bulkConfirmed,
        CancellationToken cancellationToken = default)
    {
        var killSwitch = await db.SystemSettings.FindAsync("EmergencySendingStop", cancellationToken);
        if (killSwitch is not null && string.Equals(killSwitch.Value, "true", StringComparison.OrdinalIgnoreCase))
        {
            throw new NetGsmException(NetGsmErrorCodes.SecEmergencyStopActive, "Emergency sending stop kill switch is enabled.");
        }

        if (!account.IsActive)
        {
            throw new NetGsmException(NetGsmErrorCodes.ProvServiceUnauthorized, "Target NetGSM account is disabled.");
        }

        var enabledServices = account.EnabledServicesCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(s => s.ToLowerInvariant())
            .ToHashSet();
        if (!enabledServices.Contains(serviceKey.ToLowerInvariant()))
        {
            throw new NetGsmException(
                NetGsmErrorCodes.ProvSubscriptionRequired,
                $"Service '{serviceKey}' is not enabled on NetGSM account '{account.Name}'.");
        }

        if (account.Environment == NetGsmEnvironment.Production && !account.AllowProductionOperations)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.CfgProductionBlocked,
                "Production paid operations are blocked on this account until explicitly authorized.");
        }

        if (recipientCount > account.MaxRecipientsPerBatch)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.BalBudgetExceeded,
                $"Recipient count ({recipientCount}) exceeds account MaxRecipientsPerBatch ({account.MaxRecipientsPerBatch}).");
        }

        var bulkThresholdSetting = await db.SystemSettings.FindAsync("RequireBulkConfirmationAbove", cancellationToken);
        var bulkThreshold = int.TryParse(bulkThresholdSetting?.Value, out var parsedThreshold) ? parsedThreshold : 50;
        if (recipientCount > bulkThreshold && !bulkConfirmed)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.ValInvalidParameter,
                $"Bulk transmissions above {bulkThreshold} recipients require explicit confirmation (confirmBulk=true).");
        }

        var nowUtc = DateTimeOffset.UtcNow;
        var dayStart = new DateTimeOffset(nowUtc.Year, nowUtc.Month, nowUtc.Day, 0, 0, 0, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(nowUtc.Year, nowUtc.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var unitsToday = await db.GetSpentUnitsAsync(account.Id, dayStart, cancellationToken);
        var unitsThisMonth = await db.GetSpentUnitsAsync(account.Id, monthStart, cancellationToken);

        var requestedUnits = Math.Max(estimatedSegments, recipientCount);
        if (unitsToday + requestedUnits > account.DailySmsLimit)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.BalBudgetExceeded,
                $"Daily sending limit exceeded ({unitsToday}/{account.DailySmsLimit}).");
        }

        if (unitsThisMonth + requestedUnits > account.MonthlySmsLimit)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.BalBudgetExceeded,
                $"Monthly sending limit exceeded ({unitsThisMonth}/{account.MonthlySmsLimit}).");
        }

        if (normalizedRecipients is not null)
        {
            var targets = normalizedRecipients.Distinct(StringComparer.Ordinal).ToList();
            if (targets.Count > 0)
            {
                var blocked = await db.BlacklistEntries.FirstAsync(
                    SqlFilter.Where($"AccountId = @account AND PhoneNumber IN (SELECT value COLLATE {PanelSchema.TextCollation} FROM OPENJSON(@targets))", ("@account", account.Id), ("@targets", targets)),
                    ct: cancellationToken);

                if (blocked is not null)
                {
                    throw new NetGsmException(
                        NetGsmErrorCodes.SmsRecipientBlacklisted,
                        $"Recipient {MaskingHelper.MaskPhoneNumber(blocked.PhoneNumber)} is blocked by the account blacklist.");
                }
            }
        }
    }
}

public sealed class OperationOrchestrator(PanelDatabase db)
{
    public async Task<(OperationRecord Record, TResult Result)> ExecuteIdempotentAsync<TResult>(
        NetGsmAccount account,
        Guid userId,
        string service,
        string action,
        string apiVersion,
        string idempotencyKey,
        string correlationId,
        int recipientCount,
        int totalSegments,
        bool isPaidOperation,
        string maskedTarget,
        Func<CancellationToken, Task<TResult>> executeSdkCall,
        Func<TResult, (string? ProviderJobId, OperationStatus Status, int Accepted, int Rejected, string Summary)> outcomeExtractor,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(idempotencyKey))
        {
            idempotencyKey = Guid.NewGuid().ToString("N");
        }

        var normalizedKey = idempotencyKey.Trim();
        if (normalizedKey.Length > 128)
        {
            throw new NetGsmException(NetGsmErrorCodes.ValMaxLengthExceeded, "Idempotency-Key cannot exceed 128 characters.");
        }

        var existing = await db.Operations.FirstAsync(
            SqlFilter.Where("AccountId = @account AND IdempotencyKey = @key", ("@account", account.Id), ("@key", normalizedKey)),
            ct: cancellationToken);
        if (existing is not null)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.JobDuplicateBlocked,
                $"Duplicate operation blocked for Idempotency-Key '{normalizedKey}' (existing operation {existing.Id}, status={existing.Status}).",
                correlationId: correlationId);
        }

        var record = new OperationRecord
        {
            AccountId = account.Id,
            UserId = userId,
            Service = service,
            Action = action,
            ApiVersion = apiVersion,
            IdempotencyKey = normalizedKey,
            CorrelationId = string.IsNullOrWhiteSpace(correlationId) ? Activity.Current?.TraceId.ToString() ?? Guid.NewGuid().ToString("N") : correlationId,
            Status = OperationStatus.Pending,
            RecipientCount = recipientCount,
            TotalSegments = totalSegments,
            EstimatedUnits = Math.Max(totalSegments, recipientCount),
            IsPaidOperation = isPaidOperation,
            Environment = account.Environment,
            MaskedTarget = maskedTarget,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            UpdatedAtUtc = DateTimeOffset.UtcNow
        };

        try
        {
            await db.Operations.InsertAsync(record, cancellationToken);
        }
        catch (DataWriteException ex) when (ex.IsDuplicate)
        {
            throw new NetGsmException(
                NetGsmErrorCodes.JobDuplicateBlocked,
                $"Concurrent duplicate request blocked for Idempotency-Key '{normalizedKey}'.",
                correlationId: record.CorrelationId);
        }

        try
        {
            var result = await executeSdkCall(cancellationToken);
            var (jobId, status, accepted, rejected, summary) = outcomeExtractor(result);

            if (!OperationStateMachine.CanTransition(record.Status, status))
            {
                throw new NetGsmException(NetGsmErrorCodes.JobInvalidStateTransition, $"Illegal transition {record.Status} -> {status}");
            }

            record.ProviderJobId = jobId;
            record.Status = status;
            record.AcceptedCount = accepted;
            record.RejectedCount = rejected;
            record.Summary = summary;
            record.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.Operations.UpdateAsync(record, cancellationToken);

            return (record, result);
        }
        catch (NetGsmException ex)
        {
            record.Status = ex.ErrorCode == NetGsmErrorCodes.ProvUnconfirmedOutcome
                ? OperationStatus.UnknownOutcome
                : OperationStatus.Failed;
            record.ErrorCode = ex.ErrorCode;
            record.ProviderCode = ex.ProviderCode;
            record.Summary = MaskingHelper.SanitizeForLog(ex.UserMessageEn, 250);
            record.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.Operations.UpdateAsync(record, CancellationToken.None);
            throw;
        }
    }
}

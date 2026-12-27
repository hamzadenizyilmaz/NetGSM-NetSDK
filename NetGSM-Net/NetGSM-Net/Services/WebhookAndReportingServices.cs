using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Options;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Services;

public sealed record WebhookIngestResult(string Status, Guid EventId, string? RelatedJobId, bool WasDuplicate);

public sealed class WebhookProcessor(PanelDatabase db, IOptions<PanelSecurityOptions> securityOptions, IHostEnvironment environment)
{
    public const int MaxWebhookBodyBytes = 512 * 1024;
    private const int MaxEventIdLength = 200;

    public async Task<WebhookIngestResult> ProcessInboundAsync(
        string source,
        string? receivedSecretHeader,
        string? timestampHeader,
        string rawPayload,
        string correlationId,
        CancellationToken cancellationToken = default)
    {
        var sec = securityOptions.Value;
        if (string.IsNullOrWhiteSpace(sec.WebhookSharedSecretValue))
        {
            if (!environment.IsDevelopment())
            {
                throw new NetGsmException(NetGsmErrorCodes.WebhookVerificationFailed, "Inbound webhooks are rejected until PanelSecurity:WebhookSharedSecretValue is configured.", correlationId: correlationId);
            }
        }
        else
        {
            if (string.IsNullOrWhiteSpace(receivedSecretHeader) ||
                !FixedTimeEquals(receivedSecretHeader.Trim(), sec.WebhookSharedSecretValue.Trim()))
            {
                throw new NetGsmException(NetGsmErrorCodes.WebhookVerificationFailed, "Inbound webhook secret verification failed.", correlationId: correlationId);
            }
        }

        if (!string.IsNullOrWhiteSpace(timestampHeader) &&
            DateTimeOffset.TryParse(timestampHeader, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var eventTime))
        {
            var skew = Math.Abs((DateTimeOffset.UtcNow - eventTime).TotalSeconds);
            if (skew > Math.Max(30, sec.WebhookReplayToleranceSeconds))
            {
                throw new NetGsmException(NetGsmErrorCodes.WebhookReplayBlocked, "Inbound webhook timestamp outside permitted replay tolerance window.", correlationId: correlationId);
            }
        }

        if (string.IsNullOrWhiteSpace(rawPayload) || Encoding.UTF8.GetByteCount(rawPayload) > MaxWebhookBodyBytes)
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookInvalidPayload, "Webhook payload is empty or exceeds size limit.", correlationId: correlationId);
        }

        JsonDocument doc;
        try
        {
            doc = JsonDocument.Parse(rawPayload);
        }
        catch (JsonException ex)
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookInvalidPayload, "Webhook payload is not valid JSON.", correlationId: correlationId, innerException: ex);
        }

        using (doc)
        {
            var root = doc.RootElement;
            var eventId = ExtractString(root, "eventId", "id", "uid")
                ?? Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{source}:{rawPayload}")));
            if (eventId.Length > MaxEventIdLength)
            {
                eventId = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(eventId)));
            }

            var jobId = ExtractString(root, "jobId", "jobid", "bulkid", "messageId");
            var rawStatus = ExtractString(root, "status", "deliveryStatus", "state");

            var normalizedSource = source.Trim().ToUpperInvariant();

            var existing = await db.WebhookEvents.FirstAsync(
                SqlFilter.Where("Source = @source AND ExternalEventId = @event", ("@source", normalizedSource), ("@event", eventId)),
                ct: cancellationToken);
            if (existing is not null)
            {
                return new WebhookIngestResult("DuplicateIgnored", existing.Id, existing.RelatedJobId, WasDuplicate: true);
            }

            var record = new WebhookEventRecord
            {
                Source = normalizedSource,
                ExternalEventId = eventId,
                CorrelationId = correlationId,
                RelatedJobId = jobId,
                PayloadJson = rawPayload,
                Status = "Received",
                Attempts = 1,
                ReceivedAtUtc = DateTimeOffset.UtcNow
            };

            try
            {
                await db.WebhookEvents.InsertAsync(record, cancellationToken);
            }
            catch (DataWriteException ex) when (ex.IsDuplicate)
            {
                return new WebhookIngestResult("DuplicateIgnored", record.Id, jobId, WasDuplicate: true);
            }

            try
            {
                record.Status = "Processed";
                record.ProcessedAtUtc = DateTimeOffset.UtcNow;
                await SaveWithOperationAsync(record, rawStatus, cancellationToken);
                return new WebhookIngestResult("Processed", record.Id, jobId, WasDuplicate: false);
            }
            catch (Exception ex)
            {
                record.Status = "DeadLettered";
                record.ProcessedAtUtc = null;
                record.LastError = MaskingHelper.SanitizeForLog(ex.Message, 300);
                await db.WebhookEvents.UpdateAsync(record, CancellationToken.None);
                throw new NetGsmException(NetGsmErrorCodes.WebhookProcessingFailed, "Webhook moved to dead-letter queue.", correlationId: correlationId, innerException: ex);
            }
        }
    }

    public async Task<WebhookEventRecord> ReplayDeadLetterAsync(Guid webhookEventId, CancellationToken cancellationToken = default)
    {
        var ev = await db.WebhookEvents.FindAsync(webhookEventId, cancellationToken)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "Webhook event not found.");

        var processedAt = ev.ProcessedAtUtc;
        ev.Attempts++;
        try
        {
            using var doc = JsonDocument.Parse(ev.PayloadJson);
            var rawStatus = ExtractString(doc.RootElement, "status", "deliveryStatus", "state");
            ev.Status = "Processed";
            ev.LastError = null;
            ev.ProcessedAtUtc = DateTimeOffset.UtcNow;
            await SaveWithOperationAsync(ev, rawStatus, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            ev.Status = "DeadLettered";
            ev.LastError = MaskingHelper.SanitizeForLog(ex.Message, 300);
            ev.ProcessedAtUtc = processedAt;
            await db.WebhookEvents.UpdateAsync(ev, cancellationToken);
        }

        return ev;
    }

    private async Task SaveWithOperationAsync(WebhookEventRecord record, string? rawStatus, CancellationToken ct)
    {
        var operation = await FindOperationToUpdateAsync(record.RelatedJobId, rawStatus, ct);
        await db.InTransactionAsync(async transaction =>
        {
            if (operation is not null)
            {
                await db.Operations.UpdateAsync(operation, transaction, ct);
            }

            await db.WebhookEvents.UpdateAsync(record, transaction, ct);
        }, ct);
    }

    private async Task<OperationRecord?> FindOperationToUpdateAsync(string? jobId, string? rawStatus, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(jobId) || string.IsNullOrWhiteSpace(rawStatus))
        {
            return null;
        }

        var operation = await db.Operations.FirstAsync(
            SqlFilter.Where("ProviderJobId = @job", ("@job", jobId)), "CreatedAtUtc DESC", ct);
        var nextStatus = OperationStateMachine.FromNetGsmSmsV3Status(rawStatus);
        if (operation is null || !OperationStateMachine.CanTransition(operation.Status, nextStatus))
        {
            return null;
        }

        operation.Status = nextStatus;
        operation.UpdatedAtUtc = DateTimeOffset.UtcNow;
        return operation;
    }

    private static string? ExtractString(JsonElement root, params string[] names)
    {
        if (root.ValueKind != JsonValueKind.Object)
        {
            return null;
        }

        foreach (var prop in root.EnumerateObject())
        {
            if (names.Any(n => prop.Name.Equals(n, StringComparison.OrdinalIgnoreCase)))
            {
                return prop.Value.ValueKind == JsonValueKind.String ? prop.Value.GetString() : prop.Value.ToString();
            }
        }

        return null;
    }

    private static bool FixedTimeEquals(string a, string b)
    {
        var ab = Encoding.UTF8.GetBytes(a);
        var bb = Encoding.UTF8.GetBytes(b);
        return ab.Length == bb.Length && CryptographicOperations.FixedTimeEquals(ab, bb);
    }
}

public static class ReportingExportService
{
    public static string ExportOperationsToCsv(IEnumerable<OperationRecord> operations)
    {
        var sb = new StringBuilder();
        sb.AppendLine("Id,CreatedAtTurkey,Service,Action,ApiVersion,Environment,Status,ProviderJobId,Recipients,Accepted,Rejected,Segments,MaskedTarget,ErrorCode");

        foreach (var op in operations)
        {
            var trTime = TimezoneHelper.FormatIso8601Turkey(op.CreatedAtUtc);
            sb.AppendLine(string.Join(',',
                SafeCsv(op.Id.ToString("D")),
                SafeCsv(trTime),
                SafeCsv(op.Service),
                SafeCsv(op.Action),
                SafeCsv(op.ApiVersion),
                SafeCsv(op.Environment.ToString()),
                SafeCsv(op.Status.ToString()),
                SafeCsv(op.ProviderJobId ?? string.Empty),
                op.RecipientCount.ToString(CultureInfo.InvariantCulture),
                op.AcceptedCount.ToString(CultureInfo.InvariantCulture),
                op.RejectedCount.ToString(CultureInfo.InvariantCulture),
                op.TotalSegments.ToString(CultureInfo.InvariantCulture),
                SafeCsv(op.MaskedTarget),
                SafeCsv(op.ErrorCode ?? string.Empty)));
        }

        return sb.ToString();
    }

    public static string SafeCsv(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return "\"\"";
        }

        var sanitized = value.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
        if (sanitized[0] is '=' or '+' or '-' or '@' or '\t')
        {
            sanitized = "'" + sanitized;
        }

        return $"\"{sanitized.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}

public sealed class DashboardMetricsService(PanelDatabase db)
{
    public async Task<object> GetDashboardSummaryAsync(HashSet<Guid>? allowedAccounts, DateTimeOffset? fromUtc, DateTimeOffset? toUtc, CancellationToken ct = default)
    {
        var now = DateTimeOffset.UtcNow;
        var start = fromUtc ?? now.AddDays(-30);
        var end = toUtc ?? now.AddMinutes(1);

        SqlFilter? accountFilter = null;
        SqlFilter? operationFilter = null;
        if (allowedAccounts is not null)
        {
            accountFilter = SqlFilter.Where("Id IN (SELECT CAST(value AS uniqueidentifier) FROM OPENJSON(@allowed))", ("@allowed", allowedAccounts));
            operationFilter = SqlFilter.Where("AccountId IN (SELECT CAST(value AS uniqueidentifier) FROM OPENJSON(@allowed))", ("@allowed", allowedAccounts));
        }

        var accounts = await db.Accounts.ListAsync(accountFilter, "CreatedAtUtc", ct: ct);
        var allOps = await db.Operations.ListAsync(operationFilter, "CreatedAtUtc", ct: ct);
        var rangeOps = allOps.Where(o => o.CreatedAtUtc >= start && o.CreatedAtUtc <= end).ToList();

        var totalOps = rangeOps.Count;
        var deliveredOrAccepted = rangeOps.Count(o => o.Status is OperationStatus.Delivered or OperationStatus.Queued or OperationStatus.Accepted or OperationStatus.Submitted or OperationStatus.Scheduled);
        var failedOps = rangeOps.Count(o => o.Status is OperationStatus.Failed or OperationStatus.Rejected);
        var pendingOps = rangeOps.Count(o => o.Status is OperationStatus.Pending or OperationStatus.Processing or OperationStatus.Scheduled or OperationStatus.UnknownOutcome);
        var unknownOutcomeOps = rangeOps.Count(o => o.Status == OperationStatus.UnknownOutcome);

        var dayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, TimeSpan.Zero);

        var webhookTotal = await db.WebhookEvents.CountAsync(ct: ct);
        var webhookProcessed = await db.WebhookEvents.CountAsync(SqlFilter.Where("Status = 'Processed'"), ct);
        var webhookDeadLettered = await db.WebhookEvents.CountAsync(SqlFilter.Where("Status = 'DeadLettered'"), ct);
        var emergencySetting = await db.SystemSettings.FindAsync("EmergencySendingStop", ct);

        var byService = rangeOps
            .GroupBy(o => o.Service)
            .Select(g => new
            {
                service = g.Key,
                total = g.Count(),
                failed = g.Count(x => x.Status is OperationStatus.Failed or OperationStatus.Rejected),
                segments = g.Sum(x => x.TotalSegments)
            })
            .OrderByDescending(x => x.total)
            .ToList();

        var dailySeries = rangeOps
            .GroupBy(o => TimezoneHelper.ToTurkeyTime(o.CreatedAtUtc).Date)
            .OrderBy(g => g.Key)
            .Select(g => new
            {
                date = g.Key.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                total = g.Count(),
                success = g.Count(x => x.Status is not (OperationStatus.Failed or OperationStatus.Rejected or OperationStatus.UnknownOutcome)),
                failed = g.Count(x => x.Status is OperationStatus.Failed or OperationStatus.Rejected)
            })
            .ToList();

        return new
        {
            generatedAtUtc = now,
            emergencySendingStop = string.Equals(emergencySetting?.Value, "true", StringComparison.OrdinalIgnoreCase),
            accounts = new
            {
                total = accounts.Count,
                active = accounts.Count(a => a.IsActive),
                sandbox = accounts.Count(a => a.Environment == NetGSM.Sdk.Configuration.NetGsmEnvironment.Sandbox),
                production = accounts.Count(a => a.Environment == NetGSM.Sdk.Configuration.NetGsmEnvironment.Production),
                healthy = accounts.Count(a => a.LastHealthStatus == "Healthy"),
                knownCreditSum = accounts.Where(a => a.LastKnownCreditBalance.HasValue).Sum(a => a.LastKnownCreditBalance!.Value)
            },
            operations = new
            {
                total = totalOps,
                acceptedOrDelivered = deliveredOrAccepted,
                failed = failedOps,
                pending = pendingOps,
                unknownOutcome = unknownOutcomeOps,
                successRatePercent = totalOps == 0 ? 0m : Math.Round((decimal)deliveredOrAccepted * 100m / totalOps, 2),
                errorRatePercent = totalOps == 0 ? 0m : Math.Round((decimal)failedOps * 100m / totalOps, 2),
                todayCount = allOps.Count(o => o.CreatedAtUtc >= dayStart),
                monthlyCount = allOps.Count(o => o.CreatedAtUtc >= monthStart),
                smsCount = rangeOps.Count(o => o.Service == "SMS"),
                otpCount = rangeOps.Count(o => o.Service == "OTP"),
                whatsAppCount = rangeOps.Count(o => o.Service == "WHATSAPP"),
                voiceCount = rangeOps.Count(o => o.Service == "VOICE"),
                faxCount = rangeOps.Count(o => o.Service == "FAX"),
                callCount = rangeOps.Count(o => o.Service is "LANDLINE" or "NETSANTRAL")
            },
            webhooks = new
            {
                total = webhookTotal,
                processed = webhookProcessed,
                deadLettered = webhookDeadLettered
            },
            byService,
            dailySeries,
            recentOperations = rangeOps
                .OrderByDescending(o => o.CreatedAtUtc)
                .Take(15)
                .Select(o => new
                {
                    o.Id,
                    o.AccountId,
                    o.Service,
                    o.Action,
                    status = o.Status.ToString(),
                    environment = o.Environment.ToString(),
                    o.ProviderJobId,
                    o.RecipientCount,
                    o.TotalSegments,
                    o.MaskedTarget,
                    o.ErrorCode,
                    createdAt = TimezoneHelper.FormatIso8601Turkey(o.CreatedAtUtc)
                })
                .ToList()
        };
    }
}

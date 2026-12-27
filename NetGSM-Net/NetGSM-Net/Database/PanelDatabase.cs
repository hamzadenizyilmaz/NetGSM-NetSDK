using System.Text.Json;
using Microsoft.Data.SqlClient;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Configuration;
using NetGSM.Sdk.Errors;

namespace NetGSM.Panel.Data;

public sealed class PanelDatabase
{
    public PanelDatabase(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        ConnectionString = new SqlConnectionStringBuilder(connectionString).ConnectionString;

        Users = new PanelTable<PanelUser>(this, "Users",
        [
            new("Id", u => u.Id, (u, r, i) => u.Id = r.GetGuid(i)),
            new("Username", u => u.Username, (u, r, i) => u.Username = r.GetString(i)),
            new("Email", u => u.Email, (u, r, i) => u.Email = r.GetString(i)),
            new("PasswordHash", u => u.PasswordHash, (u, r, i) => u.PasswordHash = r.GetString(i)),
            new("Role", u => u.Role, (u, r, i) => u.Role = r.GetString(i)),
            new("IsActive", u => u.IsActive, (u, r, i) => u.IsActive = r.GetBoolean(i)),
            new("FailedLoginCount", u => u.FailedLoginCount, (u, r, i) => u.FailedLoginCount = r.GetInt32(i)),
            new("LockoutUntilUtc", u => u.LockoutUntilUtc, (u, r, i) => u.LockoutUntilUtc = r.GetDateTimeOffset(i)),
            new("TokenVersion", u => u.TokenVersion, (u, r, i) => u.TokenVersion = r.GetInt32(i)),
            new("AssignedAccountIdsCsv", u => u.AssignedAccountIdsCsv, (u, r, i) => u.AssignedAccountIdsCsv = r.GetString(i)),
            new("CreatedAtUtc", u => u.CreatedAtUtc, (u, r, i) => u.CreatedAtUtc = r.GetDateTimeOffset(i)),
            new("LastLoginUtc", u => u.LastLoginUtc, (u, r, i) => u.LastLoginUtc = r.GetDateTimeOffset(i)),
            new("ConcurrencyStamp", u => u.ConcurrencyStamp, (u, r, i) => u.ConcurrencyStamp = r.GetGuid(i))
        ], new(u => u.ConcurrencyStamp, (u, v) => u.ConcurrencyStamp = v));

        Accounts = new PanelTable<NetGsmAccount>(this, "Accounts",
        [
            new("Id", a => a.Id, (a, r, i) => a.Id = r.GetGuid(i)),
            new("Name", a => a.Name, (a, r, i) => a.Name = r.GetString(i)),
            new("Environment", a => (int)a.Environment, (a, r, i) => a.Environment = (NetGsmEnvironment)r.GetInt32(i)),
            new("AllowProductionOperations", a => a.AllowProductionOperations, (a, r, i) => a.AllowProductionOperations = r.GetBoolean(i)),
            new("ProtectedApiKey", a => a.ProtectedApiKey, (a, r, i) => a.ProtectedApiKey = r.GetString(i)),
            new("ProtectedUsername", a => a.ProtectedUsername, (a, r, i) => a.ProtectedUsername = r.GetString(i)),
            new("ProtectedPassword", a => a.ProtectedPassword, (a, r, i) => a.ProtectedPassword = r.GetString(i)),
            new("ProtectedNetsippApiKey", a => a.ProtectedNetsippApiKey, (a, r, i) => a.ProtectedNetsippApiKey = r.GetString(i)),
            new("NetsantralTenant", a => a.NetsantralTenant, (a, r, i) => a.NetsantralTenant = r.GetString(i)),
            new("DefaultSender", a => a.DefaultSender, (a, r, i) => a.DefaultSender = r.GetString(i)),
            new("DefaultIysBrandCode", a => a.DefaultIysBrandCode, (a, r, i) => a.DefaultIysBrandCode = r.GetInt32(i)),
            new("EnabledServicesCsv", a => a.EnabledServicesCsv, (a, r, i) => a.EnabledServicesCsv = r.GetString(i)),
            new("CustomSmsBaseUrl", a => a.CustomSmsBaseUrl, (a, r, i) => a.CustomSmsBaseUrl = r.GetString(i)),
            new("CustomAuthBaseUrl", a => a.CustomAuthBaseUrl, (a, r, i) => a.CustomAuthBaseUrl = r.GetString(i)),
            new("IsActive", a => a.IsActive, (a, r, i) => a.IsActive = r.GetBoolean(i)),
            new("DailySmsLimit", a => a.DailySmsLimit, (a, r, i) => a.DailySmsLimit = r.GetInt32(i)),
            new("MonthlySmsLimit", a => a.MonthlySmsLimit, (a, r, i) => a.MonthlySmsLimit = r.GetInt32(i)),
            new("MaxRecipientsPerBatch", a => a.MaxRecipientsPerBatch, (a, r, i) => a.MaxRecipientsPerBatch = r.GetInt32(i)),
            new("LastKnownCreditBalance", a => a.LastKnownCreditBalance, (a, r, i) => a.LastKnownCreditBalance = SqlValue.TrimZeros(r.GetDecimal(i))),
            new("LastHealthCheckUtc", a => a.LastHealthCheckUtc, (a, r, i) => a.LastHealthCheckUtc = r.GetDateTimeOffset(i)),
            new("LastHealthStatus", a => a.LastHealthStatus, (a, r, i) => a.LastHealthStatus = r.GetString(i)),
            new("LastErrorSummary", a => a.LastErrorSummary, (a, r, i) => a.LastErrorSummary = r.GetString(i)),
            new("CreatedAtUtc", a => a.CreatedAtUtc, (a, r, i) => a.CreatedAtUtc = r.GetDateTimeOffset(i)),
            new("ConcurrencyStamp", a => a.ConcurrencyStamp, (a, r, i) => a.ConcurrencyStamp = r.GetGuid(i))
        ], new(a => a.ConcurrencyStamp, (a, v) => a.ConcurrencyStamp = v));

        Operations = new PanelTable<OperationRecord>(this, "Operations",
        [
            new("Id", o => o.Id, (o, r, i) => o.Id = r.GetGuid(i)),
            new("AccountId", o => o.AccountId, (o, r, i) => o.AccountId = r.GetGuid(i)),
            new("UserId", o => o.UserId, (o, r, i) => o.UserId = r.GetGuid(i)),
            new("Service", o => o.Service, (o, r, i) => o.Service = r.GetString(i)),
            new("Action", o => o.Action, (o, r, i) => o.Action = r.GetString(i)),
            new("ApiVersion", o => o.ApiVersion, (o, r, i) => o.ApiVersion = r.GetString(i)),
            new("IdempotencyKey", o => o.IdempotencyKey, (o, r, i) => o.IdempotencyKey = r.GetString(i)),
            new("CorrelationId", o => o.CorrelationId, (o, r, i) => o.CorrelationId = r.GetString(i)),
            new("ProviderJobId", o => o.ProviderJobId, (o, r, i) => o.ProviderJobId = r.GetString(i)),
            new("Status", o => (int)o.Status, (o, r, i) => o.Status = (OperationStatus)r.GetInt32(i)),
            new("RecipientCount", o => o.RecipientCount, (o, r, i) => o.RecipientCount = r.GetInt32(i)),
            new("AcceptedCount", o => o.AcceptedCount, (o, r, i) => o.AcceptedCount = r.GetInt32(i)),
            new("RejectedCount", o => o.RejectedCount, (o, r, i) => o.RejectedCount = r.GetInt32(i)),
            new("TotalSegments", o => o.TotalSegments, (o, r, i) => o.TotalSegments = r.GetInt32(i)),
            new("EstimatedUnits", o => o.EstimatedUnits, (o, r, i) => o.EstimatedUnits = SqlValue.TrimZeros(r.GetDecimal(i))),
            new("IsPaidOperation", o => o.IsPaidOperation, (o, r, i) => o.IsPaidOperation = r.GetBoolean(i)),
            new("Environment", o => (int)o.Environment, (o, r, i) => o.Environment = (NetGsmEnvironment)r.GetInt32(i)),
            new("MaskedTarget", o => o.MaskedTarget, (o, r, i) => o.MaskedTarget = r.GetString(i)),
            new("Summary", o => o.Summary, (o, r, i) => o.Summary = r.GetString(i)),
            new("ErrorCode", o => o.ErrorCode, (o, r, i) => o.ErrorCode = r.GetString(i)),
            new("ProviderCode", o => o.ProviderCode, (o, r, i) => o.ProviderCode = r.GetString(i)),
            new("CreatedAtUtc", o => o.CreatedAtUtc, (o, r, i) => o.CreatedAtUtc = r.GetDateTimeOffset(i)),
            new("UpdatedAtUtc", o => o.UpdatedAtUtc, (o, r, i) => o.UpdatedAtUtc = r.GetDateTimeOffset(i)),
            new("ConcurrencyStamp", o => o.ConcurrencyStamp, (o, r, i) => o.ConcurrencyStamp = r.GetGuid(i))
        ], new(o => o.ConcurrencyStamp, (o, v) => o.ConcurrencyStamp = v));

        WebhookEvents = new PanelTable<WebhookEventRecord>(this, "WebhookEvents",
        [
            new("Id", w => w.Id, (w, r, i) => w.Id = r.GetGuid(i)),
            new("AccountId", w => w.AccountId, (w, r, i) => w.AccountId = r.GetGuid(i)),
            new("Source", w => w.Source, (w, r, i) => w.Source = r.GetString(i)),
            new("ExternalEventId", w => w.ExternalEventId, (w, r, i) => w.ExternalEventId = r.GetString(i)),
            new("CorrelationId", w => w.CorrelationId, (w, r, i) => w.CorrelationId = r.GetString(i)),
            new("RelatedJobId", w => w.RelatedJobId, (w, r, i) => w.RelatedJobId = r.GetString(i)),
            new("PayloadJson", w => w.PayloadJson, (w, r, i) => w.PayloadJson = r.GetString(i)),
            new("Status", w => w.Status, (w, r, i) => w.Status = r.GetString(i)),
            new("Attempts", w => w.Attempts, (w, r, i) => w.Attempts = r.GetInt32(i)),
            new("LastError", w => w.LastError, (w, r, i) => w.LastError = r.GetString(i)),
            new("ReceivedAtUtc", w => w.ReceivedAtUtc, (w, r, i) => w.ReceivedAtUtc = r.GetDateTimeOffset(i)),
            new("ProcessedAtUtc", w => w.ProcessedAtUtc, (w, r, i) => w.ProcessedAtUtc = r.GetDateTimeOffset(i))
        ]);

        AuditLogs = new PanelTable<AuditLogEntry>(this, "AuditLogs",
        [
            new("Id", a => a.Id, (a, r, i) => a.Id = r.GetInt64(i), Generated: true),
            new("TimestampUtc", a => a.TimestampUtc, (a, r, i) => a.TimestampUtc = r.GetDateTimeOffset(i)),
            new("UserId", a => a.UserId, (a, r, i) => a.UserId = r.GetGuid(i)),
            new("Username", a => a.Username, (a, r, i) => a.Username = r.GetString(i)),
            new("Action", a => a.Action, (a, r, i) => a.Action = r.GetString(i)),
            new("ResourceType", a => a.ResourceType, (a, r, i) => a.ResourceType = r.GetString(i)),
            new("ResourceId", a => a.ResourceId, (a, r, i) => a.ResourceId = r.GetString(i)),
            new("AccountId", a => a.AccountId, (a, r, i) => a.AccountId = r.GetGuid(i)),
            new("IpAddress", a => a.IpAddress, (a, r, i) => a.IpAddress = r.GetString(i)),
            new("CorrelationId", a => a.CorrelationId, (a, r, i) => a.CorrelationId = r.GetString(i)),
            new("Success", a => a.Success, (a, r, i) => a.Success = r.GetBoolean(i)),
            new("ErrorCode", a => a.ErrorCode, (a, r, i) => a.ErrorCode = r.GetString(i)),
            new("DetailsMasked", a => a.DetailsMasked, (a, r, i) => a.DetailsMasked = r.GetString(i))
        ]);

        SystemSettings = new PanelTable<SystemSetting>(this, "SystemSettings",
        [
            new("Key", s => s.Key, (s, r, i) => s.Key = r.GetString(i)),
            new("Value", s => s.Value, (s, r, i) => s.Value = r.GetString(i)),
            new("UpdatedAtUtc", s => s.UpdatedAtUtc, (s, r, i) => s.UpdatedAtUtc = r.GetDateTimeOffset(i)),
            new("UpdatedBy", s => s.UpdatedBy, (s, r, i) => s.UpdatedBy = r.GetString(i))
        ]);

        BlacklistEntries = new PanelTable<LocalBlacklistEntry>(this, "BlacklistEntries",
        [
            new("Id", b => b.Id, (b, r, i) => b.Id = r.GetGuid(i)),
            new("AccountId", b => b.AccountId, (b, r, i) => b.AccountId = r.GetGuid(i)),
            new("PhoneNumber", b => b.PhoneNumber, (b, r, i) => b.PhoneNumber = r.GetString(i)),
            new("Reason", b => b.Reason, (b, r, i) => b.Reason = r.GetString(i)),
            new("CreatedAtUtc", b => b.CreatedAtUtc, (b, r, i) => b.CreatedAtUtc = r.GetDateTimeOffset(i))
        ]);

        Templates = new PanelTable<LocalTemplateEntry>(this, "Templates",
        [
            new("Id", t => t.Id, (t, r, i) => t.Id = r.GetGuid(i)),
            new("AccountId", t => t.AccountId, (t, r, i) => t.AccountId = r.GetGuid(i)),
            new("Name", t => t.Name, (t, r, i) => t.Name = r.GetString(i)),
            new("Channel", t => t.Channel, (t, r, i) => t.Channel = r.GetString(i)),
            new("Content", t => t.Content, (t, r, i) => t.Content = r.GetString(i)),
            new("CreatedAtUtc", t => t.CreatedAtUtc, (t, r, i) => t.CreatedAtUtc = r.GetDateTimeOffset(i))
        ]);
    }

    public string ConnectionString { get; }

    public PanelTable<PanelUser> Users { get; }
    public PanelTable<NetGsmAccount> Accounts { get; }
    public PanelTable<OperationRecord> Operations { get; }
    public PanelTable<WebhookEventRecord> WebhookEvents { get; }
    public PanelTable<AuditLogEntry> AuditLogs { get; }
    public PanelTable<SystemSetting> SystemSettings { get; }
    public PanelTable<LocalBlacklistEntry> BlacklistEntries { get; }
    public PanelTable<LocalTemplateEntry> Templates { get; }

    public async Task<SqlConnection> OpenAsync(CancellationToken ct = default)
    {
        var connection = new SqlConnection(ConnectionString);
        try
        {
            await connection.OpenAsync(ct);
            return connection;
        }
        catch (SqlException ex)
        {
            await connection.DisposeAsync();
            throw new NetGsmException(NetGsmErrorCodes.DbConnectionError, "Could not connect to SQL Server.", innerException: ex);
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }

    public async Task InTransactionAsync(Func<SqlTransaction, Task> work, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(work);
        await using var connection = await OpenAsync(ct);
        await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(ct);
        await work(transaction);
        await transaction.CommitAsync(ct);
    }

    public async Task<long> GetSpentUnitsAsync(Guid accountId, DateTimeOffset sinceUtc, CancellationToken ct = default)
    {
        await using var connection = await OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            SELECT COALESCE(SUM(CAST(CASE WHEN [TotalSegments] > [RecipientCount] THEN [TotalSegments] ELSE [RecipientCount] END AS bigint)), 0)
            FROM {PanelSchema.Name}.[Operations]
            WHERE [AccountId] = @account AND [IsPaidOperation] = 1
              AND [Status] NOT IN (@failed, @rejected) AND [CreatedAtUtc] >= @since
            """;
        command.Parameters.AddWithValue("@account", accountId);
        command.Parameters.AddWithValue("@failed", (int)OperationStatus.Failed);
        command.Parameters.AddWithValue("@rejected", (int)OperationStatus.Rejected);
        command.Parameters.AddWithValue("@since", sinceUtc);
        return (long)(await command.ExecuteScalarAsync(ct) ?? 0L);
    }

    public async Task<bool> CanConnectAsync(CancellationToken ct = default)
    {
        try
        {
            await using var connection = await OpenAsync(ct);
            await using var command = connection.CreateCommand();
            command.CommandText = $"SELECT TOP (1) 1 FROM {PanelSchema.Name}.[SystemSettings]";
            await command.ExecuteScalarAsync(ct);
            return true;
        }
        catch (Exception ex) when (ex is SqlException or NetGsmException)
        {
            return false;
        }
    }
}

public static class SqlValue
{
    public static decimal TrimZeros(decimal value) => value / 1.0000000000000000000000000000m;

    public static object ToParameter(object? value) => value switch
    {
        null => DBNull.Value,
        IEnumerable<Guid> ids => JsonSerializer.Serialize(ids),
        IEnumerable<string> texts => JsonSerializer.Serialize(texts),
        _ => value
    };
}

using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using NetGSM.Panel.Common;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Panel.Services;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Webhooks;

namespace NetGSM.Panel.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController(PanelDatabase db, DashboardMetricsService metrics) : ControllerBase
{
    [HttpGet("summary")]
    public async Task<IActionResult> Summary([FromQuery] DateTimeOffset? fromUtc = null, [FromQuery] DateTimeOffset? toUtc = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.DashboardRead);
        var user = await db.Users.FindAsync(UserAccessGuard.GetUserId(User), ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        var allowed = UserAccessGuard.GetAllowedAccountIds(user);
        var data = await metrics.GetDashboardSummaryAsync(allowed, fromUtc, toUtc, ct);
        return Ok(new { success = true, dashboard = data });
    }

    [HttpGet("diagnostics")]
    public IActionResult Diagnostics()
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.DashboardRead);
        return Ok(new
        {
            success = true,
            version = PanelConstants.ApplicationVersion,
            sdkVersion = typeof(NetGSM.Sdk.NetGsmClient).Assembly.GetName().Version?.ToString() ?? PanelConstants.ApplicationVersion,
            runtime = System.Runtime.InteropServices.RuntimeInformation.FrameworkDescription,
            serverTimeUtc = DateTimeOffset.UtcNow,
            serverTimeTurkey = TimezoneHelper.FormatIso8601Turkey(DateTimeOffset.UtcNow),
            registeredErrorCodes = NetGsmErrorCatalog.All.Count
        });
    }
}

[ApiController]
[Route("api/reports")]
[Authorize]
public sealed class ReportsController(PanelDatabase db, AuditService audit) : ControllerBase
{
    [HttpGet("operations")]
    public async Task<IActionResult> Operations(
        [FromQuery] Guid? accountId = null,
        [FromQuery] string? service = null,
        [FromQuery] string? status = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 0,
        [FromQuery] int size = 25,
        CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsRead);
        var filter = await BuildOperationsFilterAsync(accountId, service, status, search, ct);
        size = Math.Clamp(size, 1, 200);
        page = Math.Max(0, page);

        var total = await db.Operations.CountAsync(filter, ct);
        var rows = await db.Operations.ListAsync(filter, "CreatedAtUtc DESC", size, page * size, ct);

        return Ok(new
        {
            success = true,
            total,
            page,
            size,
            items = rows.Select(o => new
            {
                o.Id,
                o.AccountId,
                o.Service,
                o.Action,
                o.ApiVersion,
                environment = o.Environment.ToString(),
                status = o.Status.ToString(),
                o.ProviderJobId,
                o.IdempotencyKey,
                o.CorrelationId,
                o.RecipientCount,
                o.AcceptedCount,
                o.RejectedCount,
                o.TotalSegments,
                o.MaskedTarget,
                o.Summary,
                o.ErrorCode,
                o.ProviderCode,
                createdAt = TimezoneHelper.FormatIso8601Turkey(o.CreatedAtUtc)
            })
        });
    }

    [HttpGet("operations/export.csv")]
    public async Task<IActionResult> ExportCsv(
        [FromQuery] Guid? accountId = null,
        [FromQuery] string? service = null,
        [FromQuery] string? status = null,
        CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsExport);
        var filter = await BuildOperationsFilterAsync(accountId, service, status, null, ct);
        var rows = await db.Operations.ListAsync(filter, "CreatedAtUtc DESC", 5000, 0, ct);

        var csv = ReportingExportService.ExportOperationsToCsv(rows);
        await audit.WriteAsync(UserAccessGuard.GetUserId(User), User.Identity?.Name ?? "user", "REPORT_EXPORT_CSV", "OperationRecord", null, accountId, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"Exported {rows.Count} rows", ct);

        return File(Encoding.UTF8.GetBytes(csv), "text/csv; charset=utf-8", $"netgsm_operations_{DateTimeOffset.UtcNow:yyyyMMdd_HHmm}.csv");
    }

    private async Task<SqlFilter> BuildOperationsFilterAsync(Guid? accountId, string? service, string? status, string? search, CancellationToken ct)
    {
        var user = await db.Users.FindAsync(UserAccessGuard.GetUserId(User), ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        var allowed = UserAccessGuard.GetAllowedAccountIds(user);

        if (accountId.HasValue)
        {
            UserAccessGuard.EnsureAccountAccess(user, accountId.Value);
        }

        var filter = new SqlFilter();
        if (allowed is not null)
        {
            filter.And("AccountId IN (SELECT CAST(value AS uniqueidentifier) FROM OPENJSON(@allowed))", ("@allowed", allowed));
        }

        if (accountId.HasValue)
        {
            filter.And("AccountId = @account", ("@account", accountId.Value));
        }

        if (!string.IsNullOrWhiteSpace(service))
        {
            filter.And("Service = @service", ("@service", service.Trim().ToUpperInvariant()));
        }

        if (!string.IsNullOrWhiteSpace(status) && Enum.TryParse<OperationStatus>(status.Trim(), true, out var parsedStatus))
        {
            filter.And("Status = @status", ("@status", (int)parsedStatus));
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            filter.And(
                "CHARINDEX(@search, ProviderJobId) > 0 OR CHARINDEX(@search, CorrelationId) > 0 OR CHARINDEX(@search, MaskedTarget) > 0",
                ("@search", search.Trim()));
        }

        return filter;
    }
}

[ApiController]
[Route("api/webhooks")]
[Authorize]
public sealed class WebhooksController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    WebhookProcessor processor) : ControllerBase
{
    public sealed record RegisterSmsWebhookDto(Guid AccountId, string Url, string? Headers);

    [HttpGet("events")]
    public async Task<IActionResult> ListEvents([FromQuery] string? status = null, [FromQuery] int page = 0, [FromQuery] int size = 30, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        size = Math.Clamp(size, 1, 200);
        page = Math.Max(0, page);

        var filter = new SqlFilter();
        if (!string.IsNullOrWhiteSpace(status))
        {
            filter.And("Status = @status", ("@status", status.Trim()));
        }

        var total = await db.WebhookEvents.CountAsync(filter, ct);
        var items = await db.WebhookEvents.ListAsync(filter, "ReceivedAtUtc DESC", size, page * size, ct);
        return Ok(new { success = true, total, items });
    }

    [HttpPost("events/{id:guid}/replay")]
    public async Task<IActionResult> Replay(Guid id, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        var updated = await processor.ReplayDeadLetterAsync(id, ct);
        return Ok(new { success = true, eventRecord = updated });
    }

    [HttpPost("sms/report")]
    public async Task<IActionResult> RegisterReportWebhook([FromBody] RegisterSmsWebhookDto dto, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        var account = await LoadAuthorizedAccountAsync(dto.AccountId, ct);
        var res = await clientFactory.CreateForAccount(account).Webhooks.RegisterSmsReportWebhookAsync(
            new SmsWebhookRegistrationRequest { Url = dto.Url, Headers = dto.Headers },
            resolveDns: true,
            cancellationToken: ct);
        return StatusCode(201, new { success = true, webhook = res });
    }

    [HttpDelete("sms/report/{accountId:guid}")]
    public async Task<IActionResult> DeleteReportWebhook(Guid accountId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        var account = await LoadAuthorizedAccountAsync(accountId, ct);
        await clientFactory.CreateForAccount(account).Webhooks.DeleteSmsReportWebhookAsync(ct);
        return Ok(new { success = true });
    }

    [HttpPost("sms/inbox")]
    public async Task<IActionResult> RegisterInboxWebhook([FromBody] RegisterSmsWebhookDto dto, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        var account = await LoadAuthorizedAccountAsync(dto.AccountId, ct);
        var res = await clientFactory.CreateForAccount(account).Webhooks.RegisterSmsInboxWebhookAsync(
            new SmsWebhookRegistrationRequest { Url = dto.Url, Headers = dto.Headers },
            resolveDns: true,
            cancellationToken: ct);
        return StatusCode(201, new { success = true, webhook = res });
    }

    [HttpDelete("sms/inbox/{accountId:guid}")]
    public async Task<IActionResult> DeleteInboxWebhook(Guid accountId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        var account = await LoadAuthorizedAccountAsync(accountId, ct);
        await clientFactory.CreateForAccount(account).Webhooks.DeleteSmsInboxWebhookAsync(ct);
        return Ok(new { success = true });
    }

    private async Task<NetGsmAccount> LoadAuthorizedAccountAsync(Guid accountId, CancellationToken ct)
    {
        var user = await db.Users.FindAsync(UserAccessGuard.GetUserId(User), ct) ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        UserAccessGuard.EnsureAccountAccess(user, accountId);
        return await db.Accounts.FindAsync(accountId, ct) ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound);
    }
}

[ApiController]
[Route("api/webhooks/inbound")]
[AllowAnonymous]
public sealed class InboundWebhookController(
    WebhookProcessor processor,
    IOptions<PanelSecurityOptions> securityOptions) : ControllerBase
{
    [HttpPost("{source}")]
    [RequestSizeLimit(WebhookProcessor.MaxWebhookBodyBytes)]
    public async Task<IActionResult> Receive(string source, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(source) || source.Length > 32)
        {
            throw new NetGsmException(NetGsmErrorCodes.WebhookInvalidPayload, "Invalid webhook source.");
        }

        var sec = securityOptions.Value;
        var secretVal = Request.Headers[sec.WebhookSharedSecretHeaderName].FirstOrDefault();
        var tsHeader = Request.Headers["X-Webhook-Timestamp"].FirstOrDefault();
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        using var reader = new StreamReader(Request.Body, Encoding.UTF8);
        var rawPayload = await reader.ReadToEndAsync(ct);

        var result = await processor.ProcessInboundAsync(source, secretVal, tsHeader, rawPayload, corr, ct);
        return Ok(new { success = true, status = result.Status, eventId = result.EventId, wasDuplicate = result.WasDuplicate });
    }
}

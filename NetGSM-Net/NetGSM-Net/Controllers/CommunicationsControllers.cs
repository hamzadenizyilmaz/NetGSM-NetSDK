using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Panel.Services;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Iys;
using NetGSM.Sdk.Otp;
using NetGSM.Sdk.Sms;
using NetGSM.Sdk.WhatsApp;

namespace NetGSM.Panel.Controllers;

public sealed record PanelSmsSendRequest(
    Guid AccountId,
    string? Sender,
    List<SmsMessageItem> Messages,
    string? Encoding,
    string? StartAt,
    string? StopAt,
    string? IysFilter,
    string? ReferenceId,
    string? IdempotencyKey,
    bool ConfirmBulk = false);

public sealed record PanelSmsTemplateSendRequest(
    Guid AccountId,
    string? Sender,
    List<SmsTemplateSendItem> Templates,
    string? StartAt,
    string? StopAt,
    string? IysFilter,
    string? ReferenceId,
    string? IdempotencyKey);

public sealed record PanelOtpSendRequest(
    Guid AccountId,
    string? Sender,
    string Recipient,
    string? Text,
    string? Purpose,
    bool GenerateChallenge = false,
    string? IdempotencyKey = null);

public sealed record PanelOtpVerifyRequest(Guid AccountId, string ChallengeId, string Recipient, string Purpose, string Code);

[ApiController]
[Route("api/sms")]
[Authorize]
public sealed class SmsController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    PaidOperationGuardrailService guardrails,
    OperationOrchestrator orchestrator,
    AuditService audit) : ControllerBase
{
    [HttpPost("length")]
    public IActionResult CalculateLength([FromBody] SmsLengthRequest req)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.DashboardRead);
        var enc = (req.Encoding?.Trim().ToUpperInvariant()) switch
        {
            "TURKISH" => SmsEncodingType.Turkish,
            "UNICODE" => SmsEncodingType.Unicode,
            _ => SmsEncodingType.Default
        };

        var calc = SmsLengthCalculator.Calculate(req.Text, enc, req.AlphanumericSender);
        var optimal = SmsLengthCalculator.DetectOptimalEncoding(req.Text);
        return Ok(new { success = true, calculation = calc, recommendedEncoding = optimal.ToString().ToUpperInvariant() });
    }

    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] PanelSmsSendRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsSend);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);

        if (req.Messages is null || req.Messages.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList);
        }

        var normalizedRecipients = req.Messages.Select(m => PhoneNumberNormalizer.Normalize(m.Recipient, PhoneNumberFormatMode.E164Any)).ToList();
        var encEnum = req.Encoding?.ToUpperInvariant() switch
        {
            "TURKISH" => SmsEncodingType.Turkish,
            "UNICODE" => SmsEncodingType.Unicode,
            _ => SmsEncodingType.Default
        };

        var sender = string.IsNullOrWhiteSpace(req.Sender) ? account.DefaultSender : req.Sender.Trim();
        var isAlpha = !string.IsNullOrWhiteSpace(sender) && !sender.All(char.IsAsciiDigit);
        var totalSegments = SmsLengthCalculator.CalculateBatchTotalSegments(req.Messages.Select(m => m.Text), encEnum, isAlpha);

        await guardrails.ValidateBeforePaidOperationAsync(account, "sms", req.Messages.Count, totalSegments, normalizedRecipients, req.ConfirmBulk, ct);

        var idemp = string.IsNullOrWhiteSpace(req.IdempotencyKey)
            ? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N")
            : req.IdempotencyKey;
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var sdk = clientFactory.CreateForAccount(account);

        var (record, response) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "SMS", "SEND", "v3", idemp, corr,
            req.Messages.Count, totalSegments, isPaidOperation: true,
            maskedTarget: normalizedRecipients.Count == 1 ? MaskingHelper.MaskPhoneNumber(normalizedRecipients[0]) : $"{MaskingHelper.MaskPhoneNumber(normalizedRecipients[0])} (+{normalizedRecipients.Count - 1})",
            executeSdkCall: token => sdk.Sms.SendAsync(new SmsSendRequest
            {
                Sender = sender,
                Messages = req.Messages,
                Encoding = req.Encoding,
                StartAt = req.StartAt,
                StopAt = req.StopAt,
                IysFilter = req.IysFilter,
                ReferenceId = req.ReferenceId
            }, token),
            outcomeExtractor: r => (r.JobId, r.CanonicalStatus, r.Accepted, r.Rejected, $"Accepted={r.Accepted}, Rejected={r.Rejected}"),
            cancellationToken: ct);

        await audit.WriteAsync(user.Id, user.Username, "SMS_SENT", "OperationRecord", record.Id.ToString("D"), account.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), corr, true, null, $"JobId={response.JobId}, Accepted={response.Accepted}, Rejected={response.Rejected}", ct);
        return StatusCode(202, new { success = true, operationId = record.Id, status = record.Status.ToString(), response });
    }

    [HttpPost("send-template")]
    public async Task<IActionResult> SendFromTemplate([FromBody] PanelSmsTemplateSendRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsSend);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        if (req.Templates is null || req.Templates.Count == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsEmptyRecipientList);
        }

        var normalized = req.Templates.Select(t => PhoneNumberNormalizer.Normalize(t.Recipient, PhoneNumberFormatMode.E164Any)).ToList();
        await guardrails.ValidateBeforePaidOperationAsync(account, "sms", req.Templates.Count, req.Templates.Count, normalized, bulkConfirmed: true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var sdk = clientFactory.CreateForAccount(account);

        var (record, resp) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "SMS", "SEND_TEMPLATE", "v3", idemp, corr,
            req.Templates.Count, req.Templates.Count, true, MaskingHelper.MaskPhoneNumber(normalized[0]),
            token => sdk.Sms.SendFromTemplateAsync(new SmsTemplateSendRequest
            {
                Sender = req.Sender ?? account.DefaultSender,
                Templates = req.Templates,
                StartAt = req.StartAt,
                StopAt = req.StopAt,
                IysFilter = req.IysFilter,
                ReferenceId = req.ReferenceId
            }, token),
            r => (r.JobId, r.CanonicalStatus, r.Accepted, r.Rejected, $"TemplateJob Accepted={r.Accepted}"),
            ct);

        return StatusCode(202, new { success = true, operationId = record.Id, response = resp });
    }

    [HttpPost("{accountId:guid}/cancel/{jobId}")]
    public async Task<IActionResult> Cancel(Guid accountId, string jobId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsManage);
        var (user, account) = await ResolveAccountAsync(accountId, ct);
        var sdk = clientFactory.CreateForAccount(account);
        await sdk.Sms.CancelJobAsync(jobId, ct);

        var op = await db.Operations.FirstAsync(
            SqlFilter.Where("AccountId = @account AND ProviderJobId = @job", ("@account", accountId), ("@job", jobId)), ct: ct);
        if (op is not null && OperationStateMachine.CanTransition(op.Status, OperationStatus.Cancelled))
        {
            op.Status = OperationStatus.Cancelled;
            op.UpdatedAtUtc = DateTimeOffset.UtcNow;
            await db.Operations.UpdateAsync(op, ct);
        }

        await audit.WriteAsync(user.Id, user.Username, "SMS_CANCELLED", "SmsJob", jobId, accountId, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, "Scheduled job cancelled", ct);
        return Ok(new { success = true, jobId, status = "Cancelled" });
    }

    [HttpGet("{accountId:guid}/reports")]
    public async Task<IActionResult> Reports(Guid accountId, [FromQuery] string? jobId = null, [FromQuery] int page = 0, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var sdk = clientFactory.CreateForAccount(account);
        var resp = await sdk.Sms.GetReportsAsync(string.IsNullOrWhiteSpace(jobId) ? null : [jobId], page: page, cancellationToken: ct);
        return Ok(new { success = true, report = resp });
    }

    [HttpGet("{accountId:guid}/stats/{jobId}")]
    public async Task<IActionResult> Stats(Guid accountId, string jobId, [FromQuery] string? month = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var sdk = clientFactory.CreateForAccount(account);
        var stats = await sdk.Sms.GetStatsAsync(jobId, month, ct);
        return Ok(new { success = true, stats });
    }

    [HttpGet("{accountId:guid}/inbox")]
    public async Task<IActionResult> Inbox(Guid accountId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var sdk = clientFactory.CreateForAccount(account);
        var inbox = await sdk.Sms.GetInboxAsync(cancellationToken: ct);
        return Ok(new { success = true, inbox });
    }

    [HttpGet("{accountId:guid}/templates")]
    public async Task<IActionResult> Templates(Guid accountId, [FromQuery] string? type = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var sdk = clientFactory.CreateForAccount(account);
        var remote = await sdk.Sms.ListTemplatesAsync(type, cancellationToken: ct);
        var local = await db.Templates.ListAsync(SqlFilter.Where("AccountId = @account", ("@account", accountId)), "CreatedAtUtc DESC", ct: ct);
        return Ok(new { success = true, remoteTemplates = remote.Templates, localTemplates = local });
    }

    [HttpPost("{accountId:guid}/local-templates")]
    public async Task<IActionResult> CreateLocalTemplate(Guid accountId, [FromBody] Dictionary<string, string> body, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsManage);
        await ResolveAccountAsync(accountId, ct);
        var name = body.GetValueOrDefault("name")?.Trim();
        var content = body.GetValueOrDefault("content")?.Trim();
        var channel = body.GetValueOrDefault("channel")?.Trim().ToUpperInvariant() ?? "SMS";
        if (string.IsNullOrWhiteSpace(name) || string.IsNullOrWhiteSpace(content))
        {
            throw new NetGsmException(NetGsmErrorCodes.ValRequiredFieldMissing, "Template name and content are required.");
        }

        var entry = new LocalTemplateEntry { AccountId = accountId, Name = name, Channel = channel, Content = content };
        await db.Templates.InsertAsync(entry, ct);
        return Created(string.Empty, new { success = true, template = entry });
    }

    [HttpGet("{accountId:guid}/blacklist")]
    public async Task<IActionResult> GetBlacklist(Guid accountId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var local = await db.BlacklistEntries.ListAsync(SqlFilter.Where("AccountId = @account", ("@account", accountId)), "CreatedAtUtc DESC", ct: ct);
        SmsBlacklistResponse? remote = null;
        try
        {
            remote = await clientFactory.CreateForAccount(account).Sms.GetBlacklistAsync(cancellationToken: ct);
        }
        catch (NetGsmException)
        {
            remote = null;
        }

        return Ok(new { success = true, localBlacklist = local, remoteBlacklist = remote });
    }

    [HttpPost("{accountId:guid}/blacklist")]
    public async Task<IActionResult> AddBlacklist(Guid accountId, [FromBody] Dictionary<string, string> body, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsManage);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var phone = PhoneNumberNormalizer.Normalize(body.GetValueOrDefault("phoneNumber"), PhoneNumberFormatMode.TurkeyGsmE164Only);
        var reason = body.GetValueOrDefault("reason")?.Trim();

        var existing = SqlFilter.Where("AccountId = @account AND PhoneNumber = @phone", ("@account", accountId), ("@phone", phone));
        if (await db.BlacklistEntries.CountAsync(existing, ct) == 0)
        {
            await db.BlacklistEntries.InsertAsync(new LocalBlacklistEntry { AccountId = accountId, PhoneNumber = phone, Reason = reason }, ct);
        }

        return Ok(new { success = true, phoneNumber = phone });
    }

    [HttpDelete("{accountId:guid}/blacklist/{entryId:guid}")]
    public async Task<IActionResult> RemoveBlacklist(Guid accountId, Guid entryId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.SmsManage);
        await ResolveAccountAsync(accountId, ct);
        var removed = await db.BlacklistEntries.DeleteAsync(
            SqlFilter.Where("AccountId = @account AND Id = @id", ("@account", accountId), ("@id", entryId)), ct);
        if (removed == 0)
        {
            throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "Blacklist entry not found.");
        }

        return Ok(new { success = true });
    }

    private async Task<(PanelUser User, NetGsmAccount Account)> ResolveAccountAsync(Guid accountId, CancellationToken ct)
    {
        var userId = UserAccessGuard.GetUserId(User);
        var user = await db.Users.FindAsync(userId, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        UserAccessGuard.EnsureAccountAccess(user, accountId);

        var account = await db.Accounts.FindAsync(accountId, ct)
            ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound, "NetGSM account not found.");
        return (user, account);
    }
}

[ApiController]
[Route("api/otp")]
[Authorize]
public sealed class OtpController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    PaidOperationGuardrailService guardrails,
    OperationOrchestrator orchestrator) : ControllerBase
{
    [HttpPost("send")]
    public async Task<IActionResult> SendOtp([FromBody] PanelOtpSendRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.OtpSend);
        var userId = UserAccessGuard.GetUserId(User);
        var user = await db.Users.FindAsync(userId, ct) ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        UserAccessGuard.EnsureAccountAccess(user, req.AccountId);
        var account = await db.Accounts.FindAsync(req.AccountId, ct) ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound);

        var normalized = PhoneNumberNormalizer.Normalize(req.Recipient, PhoneNumberFormatMode.TurkeyGsmE164Only);
        await guardrails.ValidateBeforePaidOperationAsync(account, "otp", 1, 1, [normalized], bulkConfirmed: true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var sdk = clientFactory.CreateForAccount(account);

        if (req.GenerateChallenge)
        {
            var purpose = string.IsNullOrWhiteSpace(req.Purpose) ? "LOGIN_VERIFY" : req.Purpose.Trim();
            var (record, challenge) = await orchestrator.ExecuteIdempotentAsync(
                account, user.Id, "OTP", "CHALLENGE_SEND", "v3", idemp, corr,
                1, 1, true, MaskingHelper.MaskPhoneNumber(normalized),
                token => sdk.Otp.CreateAndSendChallengeAsync(normalized, purpose, code => $"Dogrulama kodunuz: {code}", req.Sender ?? account.DefaultSender, cancellationToken: token),
                c => (c.JobId, OperationStatus.Submitted, 1, 0, $"Challenge={c.ChallengeId}"),
                ct);

            return StatusCode(202, new { success = true, operationId = record.Id, challenge });
        }

        if (string.IsNullOrWhiteSpace(req.Text))
        {
            throw new NetGsmException(NetGsmErrorCodes.SmsInvalidMessage, "OTP text is required when GenerateChallenge is false.");
        }

        var (opRecord, otpResp) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "OTP", "DIRECT_SEND", "v3", idemp, corr,
            1, 1, true, MaskingHelper.MaskPhoneNumber(normalized),
            token => sdk.Otp.SendOtpAsync(new OtpSendRequest { Sender = req.Sender ?? account.DefaultSender, Recipient = normalized, Text = req.Text }, cancellationToken: token),
            r => (r.JobId, OperationStatus.Submitted, 1, 0, "OTP submitted"),
            ct);

        return StatusCode(202, new { success = true, operationId = opRecord.Id, response = otpResp });
    }
}

[ApiController]
[Route("api/whatsapp")]
[Authorize]
public sealed class WhatsAppController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    PaidOperationGuardrailService guardrails,
    OperationOrchestrator orchestrator) : ControllerBase
{
    public sealed record PanelWaTextRequest(Guid AccountId, string From, string To, string Text, string? IdempotencyKey);
    public sealed record PanelWaTemplateRequest(Guid AccountId, string From, string To, string TemplateName, string Language, List<string>? Parameters, string? IdempotencyKey);

    [HttpPost("text")]
    public async Task<IActionResult> SendText([FromBody] PanelWaTextRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WhatsAppSend);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        var normTo = PhoneNumberNormalizer.Normalize(req.To, PhoneNumberFormatMode.E164Any);
        await guardrails.ValidateBeforePaidOperationAsync(account, "whatsapp", 1, 1, [normTo], true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var sdk = clientFactory.CreateForAccount(account);

        var (record, resp) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "WHATSAPP", "SEND_TEXT", "v1", idemp, corr,
            1, 1, true, MaskingHelper.MaskPhoneNumber(normTo),
            token => sdk.WhatsApp.SendTextAsync(new WhatsAppTextRequest { From = req.From, To = normTo, Text = req.Text }, token),
            r => (r.MessageId, r.Status ? OperationStatus.Submitted : OperationStatus.Failed, r.Status ? 1 : 0, r.Status ? 0 : 1, r.Message ?? "WhatsApp text"),
            ct);

        return Ok(new { success = true, operationId = record.Id, response = resp });
    }

    [HttpPost("template")]
    public async Task<IActionResult> SendTemplate([FromBody] PanelWaTemplateRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WhatsAppSend);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        var normTo = PhoneNumberNormalizer.Normalize(req.To, PhoneNumberFormatMode.E164Any);
        await guardrails.ValidateBeforePaidOperationAsync(account, "whatsapp", 1, 1, [normTo], true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");
        var sdk = clientFactory.CreateForAccount(account);

        var (record, resp) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "WHATSAPP", "SEND_TEMPLATE", "v1", idemp, corr,
            1, 1, true, MaskingHelper.MaskPhoneNumber(normTo),
            token => sdk.WhatsApp.SendTemplateAsync(new WhatsAppTemplateRequest
            {
                From = req.From,
                To = normTo,
                TemplateName = req.TemplateName,
                Language = string.IsNullOrWhiteSpace(req.Language) ? "tr" : req.Language,
                Parameters = req.Parameters
            }, token),
            r => (r.MessageId, r.Status ? OperationStatus.Submitted : OperationStatus.Failed, r.Status ? 1 : 0, r.Status ? 0 : 1, r.Message ?? "WhatsApp template"),
            ct);

        return Ok(new { success = true, operationId = record.Id, response = resp });
    }

    [HttpGet("{accountId:guid}/templates")]
    public async Task<IActionResult> ListTemplates(Guid accountId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var resp = await clientFactory.CreateForAccount(account).WhatsApp.ListTemplatesAsync(ct);
        return Ok(new { success = true, response = resp });
    }

    [HttpGet("{accountId:guid}/profile")]
    public async Task<IActionResult> GetProfile(Guid accountId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.AccountsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var resp = await clientFactory.CreateForAccount(account).WhatsApp.GetBusinessProfileAsync(ct);
        return Ok(new { success = true, response = resp });
    }

    private async Task<(PanelUser User, NetGsmAccount Account)> ResolveAccountAsync(Guid accountId, CancellationToken ct)
    {
        var user = await db.Users.FindAsync(UserAccessGuard.GetUserId(User), ct) ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        UserAccessGuard.EnsureAccountAccess(user, accountId);
        var account = await db.Accounts.FindAsync(accountId, ct) ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound);
        return (user, account);
    }
}

[ApiController]
[Route("api/iys")]
[Authorize]
public sealed class IysController(PanelDatabase db, NetGsmAccountClientFactory clientFactory, AuditService audit) : ControllerBase
{
    public sealed record PanelIysSaveRequest(Guid AccountId, int BrandCode, string? Path, string? RefId, List<IysConsentItem> Permissions);
    public sealed record PanelIysSearchRequest(Guid AccountId, int BrandCode, string Recipient, string RecipientType, string Type);
    public sealed record PanelIysWebhookRequest(Guid AccountId, int BrandCode, string WebhookUrl, string? Path);

    [HttpPost("consents")]
    public async Task<IActionResult> SaveConsents([FromBody] PanelIysSaveRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.IysManage);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        var resp = await clientFactory.CreateForAccount(account).Iys.SaveConsentsAsync(new IysSaveConsentsRequest
        {
            BrandCode = req.BrandCode,
            Path = req.Path,
            RefId = req.RefId,
            Permissions = req.Permissions
        }, ct);

        await audit.WriteAsync(user.Id, user.Username, "IYS_CONSENT_SAVED", "IYS", req.BrandCode.ToString(System.Globalization.CultureInfo.InvariantCulture), account.Id, HttpContext.Connection.RemoteIpAddress?.ToString(), HttpContext.Items["CorrelationId"]?.ToString() ?? "", true, null, $"Count={req.Permissions.Count}", ct);
        return Ok(new { success = true, response = resp });
    }

    [HttpPost("consents/search")]
    public async Task<IActionResult> SearchConsents([FromBody] PanelIysSearchRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.IysManage);
        var (_, account) = await ResolveAccountAsync(req.AccountId, ct);
        var resp = await clientFactory.CreateForAccount(account).Iys.SearchConsentsAsync(
            req.BrandCode,
            [new IysConsentQueryItem { Recipient = req.Recipient, RecipientType = req.RecipientType, Type = req.Type }],
            cancellationToken: ct);
        return Ok(new { success = true, response = resp });
    }

    [HttpPost("webhooks")]
    public async Task<IActionResult> SaveWebhook([FromBody] PanelIysWebhookRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.WebhooksManage);
        var (_, account) = await ResolveAccountAsync(req.AccountId, ct);
        var resp = await clientFactory.CreateForAccount(account).Iys.SaveWebhookAsync(new IysWebhookRequest
        {
            BrandCode = req.BrandCode,
            Path = req.Path,
            WebhookUrl = req.WebhookUrl
        }, resolveDns: true, cancellationToken: ct);
        return Ok(new { success = true, response = resp });
    }

    private async Task<(PanelUser User, NetGsmAccount Account)> ResolveAccountAsync(Guid accountId, CancellationToken ct)
    {
        var user = await db.Users.FindAsync(UserAccessGuard.GetUserId(User), ct) ?? throw new NetGsmException(NetGsmErrorCodes.AuthInvalidSession);
        UserAccessGuard.EnsureAccountAccess(user, accountId);
        var account = await db.Accounts.FindAsync(accountId, ct) ?? throw new NetGsmException(NetGsmErrorCodes.FileNotFound);
        return (user, account);
    }
}

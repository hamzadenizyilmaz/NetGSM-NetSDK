using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using NetGSM.Panel.Data;
using NetGSM.Panel.Security;
using NetGSM.Panel.Services;
using NetGSM.Sdk.Common;
using NetGSM.Sdk.Errors;
using NetGSM.Sdk.Landline;
using NetGSM.Sdk.Netsantral;
using NetGSM.Sdk.VoiceMessage;

namespace NetGSM.Panel.Controllers;

[ApiController]
[Route("api/voice")]
[Authorize]
public sealed class VoiceMessageController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    PaidOperationGuardrailService guardrails,
    OperationOrchestrator orchestrator) : ControllerBase
{
    public sealed record PanelVoiceSendRequest(Guid AccountId, string? Text, string? AudioId, List<string> Recipients, bool CaptureKeyPress, DateTimeOffset? StartDate, DateTimeOffset? StopDate, string? IdempotencyKey);

    [HttpPost("upload")]
    [RequestSizeLimit(5 * 1024 * 1024)]
    public async Task<IActionResult> UploadAudio([FromForm] Guid accountId, [FromForm] IFormFile file, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.VoiceSend);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        if (file is null || file.Length == 0 || file.Length > VoiceMessageClient.MaxAudioSizeBytes)
        {
            throw new NetGsmException(NetGsmErrorCodes.VoiceInvalidAudioFile, "Audio file is missing or exceeds 4 MB.");
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var result = await clientFactory.CreateForAccount(account).VoiceMessage.UploadAudioAsync(file.FileName, ms.ToArray(), ct);
        return Ok(new { success = true, result });
    }

    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] PanelVoiceSendRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.VoiceSend);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        var normalized = req.Recipients.Select(r => PhoneNumberNormalizer.Normalize(r, PhoneNumberFormatMode.E164Any)).ToList();
        await guardrails.ValidateBeforePaidOperationAsync(account, "voice", normalized.Count, normalized.Count, normalized, true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        var (record, res) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "VOICE", "SEND", "v1", idemp, corr,
            normalized.Count, normalized.Count, true, MaskingHelper.MaskPhoneNumber(normalized[0]),
            token => clientFactory.CreateForAccount(account).VoiceMessage.StartVoiceMessageAsync(new VoiceMessageStartRequest
            {
                Text = req.Text,
                AudioId = req.AudioId,
                Recipients = req.Recipients,
                CaptureKeyPress = req.CaptureKeyPress,
                StartDate = req.StartDate,
                StopDate = req.StopDate
            }, token),
            r => (r.BulkOrAudioId, OperationStatus.Submitted, normalized.Count, 0, $"VoiceBulk={r.BulkOrAudioId}"),
            ct);

        return Ok(new { success = true, operationId = record.Id, result = res });
    }

    [HttpPost("{accountId:guid}/cancel/{bulkId}")]
    public async Task<IActionResult> Cancel(Guid accountId, string bulkId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.VoiceSend);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var raw = await clientFactory.CreateForAccount(account).VoiceMessage.CancelVoiceMessageAsync(bulkId, ct);
        return Ok(new { success = true, raw });
    }

    [HttpGet("{accountId:guid}/report/{bulkId}")]
    public async Task<IActionResult> Report(Guid accountId, string bulkId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var raw = await clientFactory.CreateForAccount(account).VoiceMessage.GetReportAsync(bulkId, cancellationToken: ct);
        return Ok(new { success = true, raw });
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
[Route("api/fax")]
[Authorize]
public sealed class FaxController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    PaidOperationGuardrailService guardrails,
    OperationOrchestrator orchestrator) : ControllerBase
{
    public sealed record PanelFaxSendRequest(Guid AccountId, string ReferenceId, List<string> Recipients, DateTimeOffset? StartDate, DateTimeOffset? StopDate, string? IdempotencyKey);

    [HttpPost("upload")]
    [RequestSizeLimit(9 * 1024 * 1024)]
    public async Task<IActionResult> Upload([FromForm] Guid accountId, [FromForm] string referenceId, [FromForm] IFormFile file, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.FaxSend);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        if (file is null || file.Length == 0 || file.Length > NetGSM.Sdk.Fax.FaxClient.MaxFaxFileBytes)
        {
            throw new NetGsmException(NetGsmErrorCodes.FaxInvalidFile, "Fax document is missing or exceeds 8 MB.");
        }

        using var ms = new MemoryStream();
        await file.CopyToAsync(ms, ct);
        var result = await clientFactory.CreateForAccount(account).Fax.UploadDocumentAsync(file.FileName, ms.ToArray(), referenceId, ct);
        return Ok(new { success = true, result });
    }

    [HttpPost("send")]
    public async Task<IActionResult> Send([FromBody] PanelFaxSendRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.FaxSend);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        var normalized = req.Recipients.Select(r => PhoneNumberNormalizer.Normalize(r, PhoneNumberFormatMode.E164Any)).ToList();
        await guardrails.ValidateBeforePaidOperationAsync(account, "fax", normalized.Count, normalized.Count, normalized, true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        var (record, res) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "FAX", "SEND", "v1", idemp, corr,
            normalized.Count, normalized.Count, true, MaskingHelper.MaskPhoneNumber(normalized[0]),
            token => clientFactory.CreateForAccount(account).Fax.SendFaxAsync(req.ReferenceId, req.Recipients, req.StartDate, req.StopDate, token),
            r => (r.ReferenceOrJobId, OperationStatus.Submitted, normalized.Count, 0, $"FaxJob={r.ReferenceOrJobId}"),
            ct);

        return Ok(new { success = true, operationId = record.Id, result = res });
    }

    [HttpGet("{accountId:guid}/incoming")]
    public async Task<IActionResult> Incoming(Guid accountId, [FromQuery] DateTimeOffset? startDate = null, [FromQuery] DateTimeOffset? stopDate = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.ReportsRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var end = stopDate ?? DateTimeOffset.UtcNow;
        var start = startDate ?? end.AddDays(-7);
        var faxes = await clientFactory.CreateForAccount(account).Fax.GetIncomingFaxesAsync(start, end, ct);
        return Ok(new { success = true, faxes });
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
[Route("api/landline")]
[Authorize]
public sealed class LandlineController(PanelDatabase db, NetGsmAccountClientFactory clientFactory) : ControllerBase
{
    [HttpGet("{accountId:guid}/calls")]
    public async Task<IActionResult> Calls(Guid accountId, [FromQuery] DateTimeOffset? date = null, [FromQuery] CallDirectionFilter direction = CallDirectionFilter.All, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var calls = await clientFactory.CreateForAccount(account).Landline.GetCallDetailsAsync(date, direction, ct);
        return Ok(new { success = true, calls });
    }

    [HttpGet("{accountId:guid}/voicemail")]
    public async Task<IActionResult> Voicemail(Guid accountId, [FromQuery] DateTimeOffset? startDate = null, [FromQuery] DateTimeOffset? stopDate = null, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var end = stopDate ?? DateTimeOffset.UtcNow;
        var start = startDate ?? end.AddDays(-7);
        var items = await clientFactory.CreateForAccount(account).Landline.GetVoicemailMessagesAsync(start, end, ct);
        return Ok(new { success = true, voicemails = items });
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
[Route("api/netsantral")]
[Authorize]
public sealed class NetsantralController(
    PanelDatabase db,
    NetGsmAccountClientFactory clientFactory,
    PaidOperationGuardrailService guardrails,
    OperationOrchestrator orchestrator) : ControllerBase
{
    public sealed record PanelOriginateRequest(Guid AccountId, string Extension, string Called, int RingTimeout = 30, string? IdempotencyKey = null);
    public sealed record PanelQueueRequest(Guid AccountId, string Queue, string Extension);

    [HttpPost("originate")]
    public async Task<IActionResult> Originate([FromBody] PanelOriginateRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallManage);
        var (user, account) = await ResolveAccountAsync(req.AccountId, ct);
        var normCalled = PhoneNumberNormalizer.Normalize(req.Called, PhoneNumberFormatMode.E164Any);
        await guardrails.ValidateBeforePaidOperationAsync(account, "netsantral", 1, 1, [normCalled], true, ct);

        var idemp = req.IdempotencyKey ?? Request.Headers["Idempotency-Key"].FirstOrDefault() ?? Guid.NewGuid().ToString("N");
        var corr = HttpContext.Items["CorrelationId"]?.ToString() ?? Guid.NewGuid().ToString("N");

        var (record, resp) = await orchestrator.ExecuteIdempotentAsync(
            account, user.Id, "NETSANTRAL", "ORIGINATE", "v1", idemp, corr,
            1, 1, true, MaskingHelper.MaskPhoneNumber(normCalled),
            token => clientFactory.CreateForAccount(account).Netsantral.OriginateAsync(new OriginateCallRequest
            {
                Extension = req.Extension,
                Called = req.Called,
                RingTimeout = req.RingTimeout
            }, cancellationToken: token),
            r => (r.UniqueId, OperationStatus.Submitted, 1, 0, $"Originate ext={req.Extension}"),
            ct);

        return Ok(new { success = true, operationId = record.Id, response = resp });
    }

    [HttpPost("{accountId:guid}/hangup/{uniqueId}")]
    public async Task<IActionResult> Hangup(Guid accountId, string uniqueId, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallManage);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var resp = await clientFactory.CreateForAccount(account).Netsantral.HangupAsync(uniqueId, cancellationToken: ct);
        return Ok(new { success = true, response = resp });
    }

    [HttpPost("queue/add")]
    public async Task<IActionResult> QueueAdd([FromBody] PanelQueueRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallManage);
        var (_, account) = await ResolveAccountAsync(req.AccountId, ct);
        var resp = await clientFactory.CreateForAccount(account).Netsantral.AddToQueueAsync(new QueueMemberRequest { Queue = req.Queue, Extension = req.Extension }, cancellationToken: ct);
        return Ok(new { success = true, response = resp });
    }

    [HttpPost("queue/remove")]
    public async Task<IActionResult> QueueRemove([FromBody] PanelQueueRequest req, CancellationToken ct)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallManage);
        var (_, account) = await ResolveAccountAsync(req.AccountId, ct);
        var resp = await clientFactory.CreateForAccount(account).Netsantral.RemoveFromQueueAsync(new QueueMemberRequest { Queue = req.Queue, Extension = req.Extension }, cancellationToken: ct);
        return Ok(new { success = true, response = resp });
    }

    [HttpGet("{accountId:guid}/calls")]
    public async Task<IActionResult> CallRecords(Guid accountId, [FromQuery] DateTimeOffset? startDate = null, [FromQuery] DateTimeOffset? stopDate = null, [FromQuery] int page = 1, CancellationToken ct = default)
    {
        UserAccessGuard.EnsurePermission(User, PanelPermissions.CallRead);
        var (_, account) = await ResolveAccountAsync(accountId, ct);
        var end = stopDate ?? DateTimeOffset.UtcNow;
        var start = startDate ?? end.AddDays(-7);
        var resp = await clientFactory.CreateForAccount(account).Netsantral.GetCallRecordsAsync(start, end, page: page, cancellationToken: ct);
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

using System.Text.Json.Serialization;
using NetGSM.Sdk.Common;

namespace NetGSM.Sdk.Sms;

public sealed class SmsMessageItem
{
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("recipient")]
    public string Recipient { get; init; } = string.Empty;
}

public sealed class SmsSendRequest
{
    [JsonPropertyName("sender")]
    public string? Sender { get; set; }

    [JsonPropertyName("messages")]
    public List<SmsMessageItem> Messages { get; init; } = [];

    [JsonPropertyName("encoding")]
    public string? Encoding { get; set; }

    [JsonPropertyName("startAt")]
    public string? StartAt { get; set; }

    [JsonPropertyName("stopAt")]
    public string? StopAt { get; set; }

    [JsonPropertyName("iysFilter")]
    public string? IysFilter { get; set; }

    [JsonPropertyName("partnerCode")]
    public string? PartnerCode { get; set; }

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; set; }

    [JsonPropertyName("appName")]
    public string? AppName { get; set; }
}

public sealed class SmsRejectedItem
{
    [JsonPropertyName("index")]
    public int Index { get; init; }

    [JsonPropertyName("recipient")]
    public string? Recipient { get; init; }

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }
}

public sealed class SmsSendResponse
{
    [JsonPropertyName("jobId")]
    public string JobId { get; init; } = string.Empty;

    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("accepted")]
    public int Accepted { get; init; }

    [JsonPropertyName("rejected")]
    public int Rejected { get; init; }

    [JsonPropertyName("rejectedItems")]
    public List<SmsRejectedItem> RejectedItems { get; init; } = [];

    [JsonPropertyName("rejectedItemsTruncated")]
    public bool RejectedItemsTruncated { get; init; }

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; init; }

    [JsonIgnore]
    public OperationStatus CanonicalStatus => Accepted > 0 && Rejected > 0
        ? OperationStatus.PartiallySuccessful
        : OperationStateMachine.FromNetGsmSmsV3Status(Status);
}

public sealed class SmsDirectorySendRequest
{
    [JsonPropertyName("sender")]
    public string? Sender { get; set; }

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("groupIds")]
    public List<long> GroupIds { get; init; } = [];

    [JsonPropertyName("encoding")]
    public string? Encoding { get; set; }

    [JsonPropertyName("startAt")]
    public string? StartAt { get; set; }

    [JsonPropertyName("stopAt")]
    public string? StopAt { get; set; }

    [JsonPropertyName("iysFilter")]
    public string? IysFilter { get; set; }

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; set; }
}

public sealed class SmsLengthRequest
{
    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("encoding")]
    public string Encoding { get; init; } = "DEFAULT";

    [JsonPropertyName("alphanumericSender")]
    public bool AlphanumericSender { get; init; }
}

public sealed class SmsLengthResponse
{
    [JsonPropertyName("encoding")]
    public string Encoding { get; init; } = string.Empty;

    [JsonPropertyName("length")]
    public int Length { get; init; }

    [JsonPropertyName("parts")]
    public int Parts { get; init; }

    [JsonPropertyName("limit")]
    public int Limit { get; init; }

    [JsonPropertyName("fits")]
    public bool Fits { get; init; }

    [JsonPropertyName("remaining")]
    public int Remaining { get; init; }

    [JsonPropertyName("remainingUntilNextPart")]
    public int RemainingUntilNextPart { get; init; }
}

public sealed class SmsSenderInfo
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("brandCode")]
    public int BrandCode { get; init; }

    [JsonPropertyName("usable")]
    public bool Usable { get; init; }

    [JsonPropertyName("reason")]
    public string? Reason { get; init; }
}

public sealed class SmsSendersResponse
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("senders")]
    public List<SmsSenderInfo> Senders { get; init; } = [];
}

public sealed class SmsDefaultSenderResponse
{
    [JsonPropertyName("sender")]
    public SmsSenderInfo? Sender { get; init; }
}

public sealed class SmsTemplateParameter
{
    [JsonPropertyName("name")]
    public string Name { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("maxLength")]
    public int MaxLength { get; init; }
}

public sealed class SmsTemplateInfo
{
    [JsonPropertyName("templateId")]
    public long TemplateId { get; init; }

    [JsonPropertyName("content")]
    public string Content { get; init; } = string.Empty;

    [JsonPropertyName("type")]
    public string Type { get; init; } = string.Empty;

    [JsonPropertyName("description")]
    public string? Description { get; init; }

    [JsonPropertyName("public")]
    public bool IsPublic { get; init; }

    [JsonPropertyName("parameters")]
    public List<SmsTemplateParameter> Parameters { get; init; } = [];

    [JsonPropertyName("createdAt")]
    public DateTimeOffset? CreatedAt { get; init; }
}

public sealed class SmsTemplatesResponse
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("total")]
    public int Total { get; init; }

    [JsonPropertyName("totalPages")]
    public int TotalPages { get; init; }

    [JsonPropertyName("templates")]
    public List<SmsTemplateInfo> Templates { get; init; } = [];
}

public sealed class SmsTemplateSendItem
{
    [JsonPropertyName("templateId")]
    public long TemplateId { get; init; }

    [JsonPropertyName("recipient")]
    public string Recipient { get; init; } = string.Empty;

    [JsonPropertyName("parameters")]
    public Dictionary<string, string> Parameters { get; init; } = [];
}

public sealed class SmsTemplateSendRequest
{
    [JsonPropertyName("sender")]
    public string? Sender { get; set; }

    [JsonPropertyName("templates")]
    public List<SmsTemplateSendItem> Templates { get; init; } = [];

    [JsonPropertyName("startAt")]
    public string? StartAt { get; set; }

    [JsonPropertyName("stopAt")]
    public string? StopAt { get; set; }

    [JsonPropertyName("iysFilter")]
    public string? IysFilter { get; set; }

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; set; }
}

public sealed class SmsReportEntry
{
    [JsonPropertyName("jobId")]
    public string? JobId { get; init; }

    [JsonPropertyName("number")]
    public string? Number { get; init; }

    [JsonPropertyName("status")]
    public string? Status { get; init; }

    [JsonPropertyName("operator")]
    public string? Operator { get; init; }

    [JsonPropertyName("messageLength")]
    public int MessageLength { get; init; }

    [JsonPropertyName("deliveredAt")]
    public DateTimeOffset? DeliveredAt { get; init; }

    [JsonPropertyName("failReason")]
    public string? FailReason { get; init; }

    [JsonPropertyName("referenceId")]
    public string? ReferenceId { get; init; }
}

public sealed class SmsReportResponse
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("reports")]
    public List<SmsReportEntry> Reports { get; init; } = [];
}

public sealed class SmsStatEntry
{
    [JsonPropertyName("status")]
    public string Status { get; init; } = string.Empty;

    [JsonPropertyName("failReason")]
    public string? FailReason { get; init; }

    [JsonPropertyName("messageCount")]
    public int MessageCount { get; init; }

    [JsonPropertyName("totalParts")]
    public int TotalParts { get; init; }

    [JsonPropertyName("domestic")]
    public bool Domestic { get; init; }

    [JsonPropertyName("charging")]
    public string? Charging { get; init; }

    [JsonPropertyName("chargeDescription")]
    public string? ChargeDescription { get; init; }
}

public sealed class SmsStatsResponse
{
    [JsonPropertyName("jobId")]
    public string JobId { get; init; } = string.Empty;

    [JsonPropertyName("month")]
    public string Month { get; init; } = string.Empty;

    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("stats")]
    public List<SmsStatEntry> Stats { get; init; } = [];
}

public sealed class SmsInboxMessage
{
    [JsonPropertyName("id")]
    public string Id { get; init; } = string.Empty;

    [JsonPropertyName("jobId")]
    public string? JobId { get; init; }

    [JsonPropertyName("sender")]
    public string Sender { get; init; } = string.Empty;

    [JsonPropertyName("text")]
    public string Text { get; init; } = string.Empty;

    [JsonPropertyName("operator")]
    public string? Operator { get; init; }

    [JsonPropertyName("receivedAt")]
    public DateTimeOffset? ReceivedAt { get; init; }
}

public sealed class SmsInboxResponse
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("messages")]
    public List<SmsInboxMessage> Messages { get; init; } = [];

    [JsonPropertyName("truncated")]
    public bool Truncated { get; init; }
}

public sealed class SmsBlacklistResponse
{
    [JsonPropertyName("count")]
    public int Count { get; init; }

    [JsonPropertyName("page")]
    public int Page { get; init; }

    [JsonPropertyName("number")]
    public string? Number { get; init; }

    [JsonPropertyName("numbers")]
    public List<string> Numbers { get; init; } = [];
}

public sealed class SmsBlacklistAddResponse
{
    [JsonPropertyName("addedNumbers")]
    public List<string> AddedNumbers { get; init; } = [];

    [JsonPropertyName("existingNumbers")]
    public List<string> ExistingNumbers { get; init; } = [];
}

public sealed class SmsBlacklistRemoveResponse
{
    [JsonPropertyName("removedNumbers")]
    public List<string> RemovedNumbers { get; init; } = [];

    [JsonPropertyName("notFoundNumbers")]
    public List<string> NotFoundNumbers { get; init; } = [];
}

public sealed class SmsV2MessageItem
{
    [JsonPropertyName("msg")]
    public string Msg { get; init; } = string.Empty;

    [JsonPropertyName("no")]
    public string No { get; init; } = string.Empty;
}

public sealed class SmsV2SendRequest
{
    [JsonPropertyName("msgheader")]
    public string MsgHeader { get; init; } = string.Empty;

    [JsonPropertyName("messages")]
    public List<SmsV2MessageItem> Messages { get; init; } = [];

    [JsonPropertyName("encoding")]
    public string? Encoding { get; set; }

    [JsonPropertyName("iysfilter")]
    public string? IysFilter { get; set; }

    [JsonPropertyName("partnercode")]
    public string? PartnerCode { get; set; }
}

public sealed class SmsV2SendResponse
{
    [JsonPropertyName("code")]
    public string Code { get; init; } = string.Empty;

    [JsonPropertyName("jobid")]
    public string? JobId { get; init; }

    [JsonPropertyName("description")]
    public string? Description { get; init; }
}

namespace NetGSM.Sdk.Common;

public enum OperationStatus
{
    Pending = 0,
    Scheduled = 1,
    Queued = 2,
    Processing = 3,
    Accepted = 4,
    Submitted = 5,
    Delivered = 6,
    PartiallySuccessful = 7,
    Failed = 8,
    Rejected = 9,
    Expired = 10,
    Cancelled = 11,
    UnknownOutcome = 12
}

public static class OperationStateMachine
{
    private static readonly HashSet<OperationStatus> TerminalStates =
    [
        OperationStatus.Delivered,
        OperationStatus.Failed,
        OperationStatus.Rejected,
        OperationStatus.Expired,
        OperationStatus.Cancelled
    ];

    public static bool IsTerminal(OperationStatus status) => TerminalStates.Contains(status);

    public static bool CanTransition(OperationStatus current, OperationStatus next)
    {
        if (current == next)
        {
            return true;
        }

        if (IsTerminal(current))
        {
            return false;
        }

        return current switch
        {
            OperationStatus.Pending => next is OperationStatus.Scheduled or OperationStatus.Queued or OperationStatus.Processing
                or OperationStatus.Accepted or OperationStatus.Submitted or OperationStatus.PartiallySuccessful
                or OperationStatus.Failed or OperationStatus.Rejected or OperationStatus.Cancelled or OperationStatus.UnknownOutcome,

            OperationStatus.Scheduled => next is OperationStatus.Queued or OperationStatus.Processing or OperationStatus.Accepted
                or OperationStatus.Submitted or OperationStatus.Delivered or OperationStatus.PartiallySuccessful
                or OperationStatus.Failed or OperationStatus.Rejected or OperationStatus.Expired or OperationStatus.Cancelled
                or OperationStatus.UnknownOutcome,

            OperationStatus.Processing => next is OperationStatus.Scheduled or OperationStatus.Queued or OperationStatus.Accepted
                or OperationStatus.Submitted or OperationStatus.Delivered or OperationStatus.PartiallySuccessful
                or OperationStatus.Failed or OperationStatus.Rejected or OperationStatus.Cancelled or OperationStatus.UnknownOutcome,

            OperationStatus.Queued => next is OperationStatus.Accepted or OperationStatus.Submitted or OperationStatus.Delivered
                or OperationStatus.PartiallySuccessful or OperationStatus.Failed or OperationStatus.Rejected
                or OperationStatus.Expired or OperationStatus.Cancelled,

            OperationStatus.Accepted or OperationStatus.Submitted => next is OperationStatus.Delivered
                or OperationStatus.PartiallySuccessful or OperationStatus.Failed or OperationStatus.Rejected
                or OperationStatus.Expired or OperationStatus.Cancelled,

            OperationStatus.PartiallySuccessful => next is OperationStatus.Delivered or OperationStatus.Failed or OperationStatus.Expired,

            OperationStatus.UnknownOutcome => next is OperationStatus.Scheduled or OperationStatus.Queued or OperationStatus.Accepted
                or OperationStatus.Submitted or OperationStatus.Delivered or OperationStatus.PartiallySuccessful
                or OperationStatus.Failed or OperationStatus.Rejected or OperationStatus.Expired or OperationStatus.Cancelled,

            _ => false
        };
    }

    public static OperationStatus FromNetGsmSmsV3Status(string? status) => status?.Trim().ToUpperInvariant() switch
    {
        "QUEUED" => OperationStatus.Queued,
        "SCHEDULED" => OperationStatus.Scheduled,
        "PENDING" => OperationStatus.Submitted,
        "DELIVERED" => OperationStatus.Delivered,
        "NOT_DELIVERED" => OperationStatus.Failed,
        "CANCELLED" => OperationStatus.Cancelled,
        "EXPIRED" => OperationStatus.Expired,
        "REJECTED" => OperationStatus.Rejected,
        _ => OperationStatus.UnknownOutcome
    };
}

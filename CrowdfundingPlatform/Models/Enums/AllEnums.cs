public enum ProjectStatus
{
    Draft,
    UnderModeration,
    NeedsRevision,
    AwaitingStart,
    Active,
    Successful,
    Failed,
    Blocked
}

public enum ModerationVerdict
{
    Approved,
    NeedsRevision,
    Rejected
}

public enum FundingModel
{
    AllOrNothing,
    Flexible
}

public enum DeliveryStatus
{
    AwaitingShipment,
    Shipped,
    Delivered
}

public enum TransactionStatus
{
    Processing,
    Succeeded,
    Failed
}

public enum Currency
{
    UAH,
    USD,
    EUR
}

public enum ContributionStatus
{
    PendingPayment,
    Paid,
    Refunded,
    Cancelled
}

public enum TransactionType
{
    Payment,
    Refund,
    Payout
}
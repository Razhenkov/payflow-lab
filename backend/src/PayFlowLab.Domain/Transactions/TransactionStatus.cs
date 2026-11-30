namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// Business status of a simulated transaction.
/// </summary>
public enum TransactionStatus
{
    Pending = 1,
    Approved = 2,
    Declined = 3,
    Failed = 4,
    TimedOut = 5
}

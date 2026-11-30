namespace PayFlowLab.Domain.Transactions;

public enum TransactionEventType
{
    TransactionCreated = 1,
    AuthorizationRequested = 2,
    AcquirerResponseReceived = 3,
    TransactionApproved = 4,
    TransactionDeclined = 5,
    TransactionFailed = 6,
    TransactionTimedOut = 7
}

using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Transactions;

public sealed class InvalidTransactionStateException : DomainException
{
    public InvalidTransactionStateException(string message)
        : base(message)
    {
    }

    public static InvalidTransactionStateException ForTransition(TransactionStatus from, TransactionStatus to) =>
        new($"Transaction status cannot change from {from} to {to}.");
}

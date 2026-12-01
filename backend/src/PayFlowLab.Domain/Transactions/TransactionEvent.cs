namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// A processing event recorded on a transaction. <paramref name="Sequence"/> is 1-based and gives the
/// order within the transaction. Descriptions must never contain card data.
/// </summary>
public sealed record TransactionEvent(int Sequence, TransactionEventType Type, DateTime OccurredAtUtc, string Description);

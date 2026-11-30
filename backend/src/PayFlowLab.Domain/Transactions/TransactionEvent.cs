namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// A processing event recorded on a transaction. Descriptions must never contain card data.
/// </summary>
public sealed record TransactionEvent(TransactionEventType Type, DateTime OccurredAtUtc, string Description);

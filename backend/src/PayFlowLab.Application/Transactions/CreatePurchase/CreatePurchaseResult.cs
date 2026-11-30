namespace PayFlowLab.Application.Transactions.CreatePurchase;

/// <param name="Transaction">The processed (or, for a replay, the original) transaction.</param>
/// <param name="WasReplayed">True when an idempotent replay returned an existing transaction.</param>
public sealed record CreatePurchaseResult(TransactionDto Transaction, bool WasReplayed);

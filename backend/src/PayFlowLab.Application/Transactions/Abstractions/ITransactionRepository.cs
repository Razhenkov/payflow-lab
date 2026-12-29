using PayFlowLab.Application.Transactions.ListTransactions;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions.Abstractions;

public interface ITransactionRepository
{
    /// <summary>
    /// Atomically adds the transaction. If it carries an idempotency key that is already used by
    /// the same merchant, nothing is added and the existing transaction is returned instead.
    /// Returns <c>null</c> when the transaction was added.
    /// </summary>
    Task<Transaction?> AddOrGetExistingAsync(Transaction transaction, CancellationToken cancellationToken);

    Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken);

    Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>The merchant's transaction with this idempotency key, or null. Read-only.</summary>
    Task<Transaction?> FindByIdempotencyKeyAsync(
        string merchantId,
        string idempotencyKey,
        CancellationToken cancellationToken);

    /// <summary>
    /// Returns up to <paramref name="limit"/> summaries matching the criteria, in the criteria's sort order
    /// with the ID as tie-breaker, starting after <see cref="TransactionListCriteria.After"/> when set.
    /// Read-only; implementations should project without loading processing events.
    /// </summary>
    Task<IReadOnlyList<TransactionSummaryDto>> ListAsync(
        TransactionListCriteria criteria,
        int limit,
        CancellationToken cancellationToken);
}

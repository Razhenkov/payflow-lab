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
}

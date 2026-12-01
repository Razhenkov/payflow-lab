using System.Collections.Concurrent;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.UnitTests.TestDoubles;

/// <summary>
/// Process-local, thread-safe transaction store for unit tests (production uses EfTransactionRepository).
/// Data is lost on restart. Aggregates are stored by reference.
/// </summary>
public sealed class InMemoryTransactionRepository : ITransactionRepository
{
    private readonly ConcurrentDictionary<Guid, Transaction> _transactions = new();
    private readonly ConcurrentDictionary<(string MerchantId, string IdempotencyKey), Guid> _idempotencyIndex = new();

    public Task<Transaction?> AddOrGetExistingAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        cancellationToken.ThrowIfCancellationRequested();

        // Add to the main store first: when an index entry exists, its transaction is always readable.
        if (!_transactions.TryAdd(transaction.Id, transaction))
        {
            throw new InvalidOperationException($"Transaction '{transaction.Id}' already exists.");
        }

        if (transaction.IdempotencyKey is null)
        {
            return Task.FromResult<Transaction?>(null);
        }

        var indexKey = (transaction.MerchantId, transaction.IdempotencyKey);
        var winningId = _idempotencyIndex.GetOrAdd(indexKey, transaction.Id);

        if (winningId == transaction.Id)
        {
            return Task.FromResult<Transaction?>(null);
        }

        _transactions.TryRemove(transaction.Id, out _);
        return Task.FromResult<Transaction?>(_transactions[winningId]);
    }

    public Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        cancellationToken.ThrowIfCancellationRequested();

        if (!_transactions.ContainsKey(transaction.Id))
        {
            throw new InvalidOperationException($"Transaction '{transaction.Id}' does not exist.");
        }

        _transactions[transaction.Id] = transaction;
        return Task.CompletedTask;
    }

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_transactions.GetValueOrDefault(id));
    }
}

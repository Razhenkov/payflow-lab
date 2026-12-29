using System.Collections.Concurrent;
using PayFlowLab.Application.Transactions;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Application.Transactions.ListTransactions;
using PayFlowLab.Domain.Common;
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

    /// <summary>Every stored transaction.</summary>
    public IReadOnlyCollection<Transaction> All => _transactions.Values.ToArray();

    public Task<Transaction?> FindByIdempotencyKeyAsync(
        string merchantId,
        string idempotencyKey,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(
            _idempotencyIndex.TryGetValue((merchantId, idempotencyKey), out var id)
                ? _transactions.GetValueOrDefault(id)
                : null);
    }

    /// <summary>The criteria most recently passed to <see cref="ListAsync"/>; null if never called.</summary>
    public TransactionListCriteria? LastListCriteria { get; private set; }

    public Task<IReadOnlyList<TransactionSummaryDto>> ListAsync(
        TransactionListCriteria criteria,
        int limit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        cancellationToken.ThrowIfCancellationRequested();
        LastListCriteria = criteria;
        LastListLimit = limit;

        if (criteria.SortBy != TransactionSortField.CreatedAt || criteria.SortDirection != SortDirection.Descending)
        {
            throw new NotSupportedException("The in-memory double only supports the default sort (createdAt desc).");
        }

        // Simple LINQ version for handler tests; filtering, sorting and keysets are covered against PostgreSQL.
        // IDs compare as ordinal strings, like PostgreSQL's bytewise uuid order.
        var after = criteria.After;
        IReadOnlyList<TransactionSummaryDto> items = _transactions.Values
            .Where(t => criteria.MerchantId is null || t.MerchantId == criteria.MerchantId)
            .Where(t => criteria.TerminalId is null || t.TerminalId == criteria.TerminalId)
            .Where(t => criteria.Statuses.Count == 0 || criteria.Statuses.Contains(t.Status))
            .Where(t => after is null
                        || t.CreatedAtUtc < after.CreatedAtUtc
                        || (t.CreatedAtUtc == after.CreatedAtUtc
                            && string.CompareOrdinal(t.Id.ToString(), after.Id.ToString()) < 0))
            .OrderByDescending(t => t.CreatedAtUtc)
            .ThenByDescending(t => t.Id.ToString(), StringComparer.Ordinal)
            .Take(limit)
            .Select(t => new TransactionSummaryDto(
                t.Id, t.Type, t.Status, t.ProcessingOutcome, t.Amount.Amount, t.Amount.Currency.Code,
                t.MerchantId, t.TerminalId, t.MaskedPan.Value, t.MerchantReference,
                t.AcquirerResponse?.ResponseCode, t.CreatedAtUtc, t.CompletedAtUtc))
            .ToArray();

        return Task.FromResult(items);
    }

    /// <summary>The limit most recently passed to <see cref="ListAsync"/>.</summary>
    public int? LastListLimit { get; private set; }
}

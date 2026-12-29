using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayFlowLab.Application.Transactions;
using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Application.Transactions.ListTransactions;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;
using PayFlowLab.Infrastructure.Persistence;
using PayFlowLab.Infrastructure.Persistence.Configurations;

namespace PayFlowLab.Infrastructure.Transactions;

/// <summary>
/// PostgreSQL-backed transaction store. Scoped: one instance (and one DbContext) per request.
/// </summary>
public sealed class EfTransactionRepository : ITransactionRepository
{
    private readonly PayFlowLabDbContext _dbContext;

    public EfTransactionRepository(PayFlowLabDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Transaction?> AddOrGetExistingAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (transaction.IdempotencyKey is not null)
        {
            var existing = await FindByIdempotencyKeyAsync(
                transaction.MerchantId, transaction.IdempotencyKey, cancellationToken);
            if (existing is not null)
            {
                return existing;
            }
        }

        _dbContext.Transactions.Add(transaction);

        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException ex) when (IsIdempotencyKeyViolation(ex))
        {
            // A concurrent request with the same key won the insert. Forget our copy
            // (including its owned events) and return the winner.
            _dbContext.ChangeTracker.Clear();

            return await FindByIdempotencyKeyAsync(
                       transaction.MerchantId, transaction.IdempotencyKey!, cancellationToken)
                   ?? throw new InvalidOperationException(
                       "Idempotency key conflict reported, but the existing transaction was not found.", ex);
        }
    }

    public async Task UpdateAsync(Transaction transaction, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        if (_dbContext.Entry(transaction).State == EntityState.Detached)
        {
            // Updates are only supported for aggregates added or loaded in this unit of work,
            // so new events are inserted rather than mistaken for existing rows.
            throw new InvalidOperationException(
                $"Transaction '{transaction.Id}' is not tracked by this repository instance.");
        }

        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Transaction?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == id, cancellationToken);

    public async Task<IReadOnlyList<TransactionSummaryDto>> ListAsync(
        TransactionListCriteria criteria,
        int limit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var query = ApplyFilters(_dbContext.Transactions.AsNoTracking(), criteria);
        query = ApplyCursor(query, criteria);

        // Projection: EF selects only these columns and never joins the owned events table.
        // Currency and MaskedPan are read through their value converters, then unwrapped.
        var rows = await ApplySorting(query, criteria)
            .Take(limit)
            .Select(t => new
            {
                t.Id,
                t.Type,
                t.Status,
                t.ProcessingOutcome,
                t.Amount.Amount,
                t.Amount.Currency,
                t.MerchantId,
                t.TerminalId,
                t.MaskedPan,
                t.MerchantReference,
                AcquirerResponseCode = t.AcquirerResponse == null ? null : t.AcquirerResponse.ResponseCode,
                t.CreatedAtUtc,
                t.CompletedAtUtc
            })
            .ToListAsync(cancellationToken);

        var items = rows
            .Select(r => new TransactionSummaryDto(
                r.Id,
                r.Type,
                r.Status,
                r.ProcessingOutcome,
                r.Amount,
                r.Currency.Code,
                r.MerchantId,
                r.TerminalId,
                r.MaskedPan.Value,
                r.MerchantReference,
                r.AcquirerResponseCode,
                r.CreatedAtUtc,
                r.CompletedAtUtc))
            .ToArray();

        return items;
    }

    // Keyset paging: continue strictly after the cursor's (sort value, id) in the sort direction.
    // Guid.CompareTo is translated to a uuid comparison (PostgreSQL orders uuids bytewise).
    private static IQueryable<Transaction> ApplyCursor(IQueryable<Transaction> query, TransactionListCriteria criteria)
    {
        if (criteria.After is not { } after)
        {
            return query;
        }

        var id = after.Id;

        return (criteria.SortBy, criteria.SortDirection) switch
        {
            (TransactionSortField.CreatedAt, SortDirection.Descending) => query.Where(t =>
                t.CreatedAtUtc < after.CreatedAtUtc
                || (t.CreatedAtUtc == after.CreatedAtUtc && t.Id.CompareTo(id) < 0)),
            (TransactionSortField.CreatedAt, SortDirection.Ascending) => query.Where(t =>
                t.CreatedAtUtc > after.CreatedAtUtc
                || (t.CreatedAtUtc == after.CreatedAtUtc && t.Id.CompareTo(id) > 0)),
            (TransactionSortField.Amount, SortDirection.Descending) => query.Where(t =>
                t.Amount.Amount < after.Amount
                || (t.Amount.Amount == after.Amount && t.Id.CompareTo(id) < 0)),
            (TransactionSortField.Amount, SortDirection.Ascending) => query.Where(t =>
                t.Amount.Amount > after.Amount
                || (t.Amount.Amount == after.Amount && t.Id.CompareTo(id) > 0)),
            _ => throw new ArgumentOutOfRangeException(
                nameof(criteria), $"Unsupported sort: {criteria.SortBy} {criteria.SortDirection}.")
        };
    }

    private static IQueryable<Transaction> ApplyFilters(IQueryable<Transaction> query, TransactionListCriteria criteria)
    {
        if (criteria.MerchantId is { } merchantId)
        {
            query = query.Where(t => t.MerchantId == merchantId);
        }

        if (criteria.TerminalId is { } terminalId)
        {
            query = query.Where(t => t.TerminalId == terminalId);
        }

        if (criteria.Statuses.Count > 0)
        {
            var statuses = criteria.Statuses.ToArray();
            query = query.Where(t => statuses.Contains(t.Status));
        }

        if (criteria.Type is { } type)
        {
            query = query.Where(t => t.Type == type);
        }

        if (criteria.ProcessingOutcome is { } outcome)
        {
            query = query.Where(t => t.ProcessingOutcome == outcome);
        }

        if (criteria.Currency is { } currency)
        {
            query = query.Where(t => t.Amount.Currency == currency);
        }

        if (criteria.MerchantReference is { } merchantReference)
        {
            query = query.Where(t => t.MerchantReference == merchantReference);
        }

        if (criteria.CreatedFromUtc is { } from)
        {
            query = query.Where(t => t.CreatedAtUtc >= from);
        }

        if (criteria.CreatedToUtc is { } to)
        {
            query = query.Where(t => t.CreatedAtUtc < to);
        }

        if (criteria.MinAmount is { } minAmount)
        {
            query = query.Where(t => t.Amount.Amount >= minAmount);
        }

        if (criteria.MaxAmount is { } maxAmount)
        {
            query = query.Where(t => t.Amount.Amount <= maxAmount);
        }

        return query;
    }

    // The ID is always the tie-breaker, in the same direction, so pages are stable for equal values.
    private static IQueryable<Transaction> ApplySorting(IQueryable<Transaction> query, TransactionListCriteria criteria) =>
        (criteria.SortBy, criteria.SortDirection) switch
        {
            (TransactionSortField.Amount, SortDirection.Ascending) =>
                query.OrderBy(t => t.Amount.Amount).ThenBy(t => t.Id),
            (TransactionSortField.Amount, SortDirection.Descending) =>
                query.OrderByDescending(t => t.Amount.Amount).ThenByDescending(t => t.Id),
            (TransactionSortField.CreatedAt, SortDirection.Ascending) =>
                query.OrderBy(t => t.CreatedAtUtc).ThenBy(t => t.Id),
            (TransactionSortField.CreatedAt, SortDirection.Descending) =>
                query.OrderByDescending(t => t.CreatedAtUtc).ThenByDescending(t => t.Id),
            _ => throw new ArgumentOutOfRangeException(
                nameof(criteria), $"Unsupported sort: {criteria.SortBy} {criteria.SortDirection}.")
        };

    public Task<Transaction?> FindByIdempotencyKeyAsync(
        string merchantId,
        string idempotencyKey,
        CancellationToken cancellationToken) =>
        _dbContext.Transactions
            .AsNoTracking()
            .FirstOrDefaultAsync(
                t => t.MerchantId == merchantId && t.IdempotencyKey == idempotencyKey,
                cancellationToken);

    private static bool IsIdempotencyKeyViolation(DbUpdateException ex) =>
        ex.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: TransactionConfiguration.IdempotencyIndexName
        };
}

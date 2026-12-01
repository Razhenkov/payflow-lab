using Microsoft.EntityFrameworkCore;
using Npgsql;
using PayFlowLab.Application.Transactions.Abstractions;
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

    private Task<Transaction?> FindByIdempotencyKeyAsync(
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

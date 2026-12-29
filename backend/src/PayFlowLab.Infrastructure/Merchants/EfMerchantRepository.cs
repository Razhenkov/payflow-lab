using Microsoft.EntityFrameworkCore;
using PayFlowLab.Application.Merchants;
using PayFlowLab.Application.Merchants.Abstractions;
using PayFlowLab.Application.Merchants.ListMerchants;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.Infrastructure.Persistence;

namespace PayFlowLab.Infrastructure.Merchants;

/// <summary>PostgreSQL-backed merchant store. Scoped: one instance (and one DbContext) per request.</summary>
public sealed class EfMerchantRepository : IMerchantRepository
{
    private readonly PayFlowLabDbContext _dbContext;

    public EfMerchantRepository(PayFlowLabDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task AddAsync(Merchant merchant, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(merchant);

        _dbContext.Merchants.Add(merchant);
        await _dbContext.SaveChangesAsync(cancellationToken);
    }

    public Task<Merchant?> GetForUpdateAsync(Guid merchantId, CancellationToken cancellationToken) =>
        _dbContext.Merchants.FirstOrDefaultAsync(m => m.Id == merchantId, cancellationToken);

    public async Task<MerchantDto?> GetAsync(Guid merchantId, CancellationToken cancellationToken)
    {
        var merchant = await _dbContext.Merchants
            .AsNoTracking()
            .FirstOrDefaultAsync(m => m.Id == merchantId, cancellationToken);

        return merchant is null ? null : MerchantDto.FromDomain(merchant);
    }

    public async Task<IReadOnlyList<MerchantDto>> ListAsync(
        MerchantListCriteria criteria,
        int limit,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(criteria);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);

        var query = _dbContext.Merchants.AsNoTracking();

        if (criteria.Status is { } status)
        {
            query = query.Where(m => m.Status == status);
        }

        if (criteria.MerchantId is { } merchantId)
        {
            query = query.Where(m => m.Id == merchantId);
        }

        if (criteria.NameContains is { } name)
        {
            var pattern = $"%{EscapeLikePattern(name)}%";
            query = query.Where(m => EF.Functions.ILike(m.Name, pattern, @"\"));
        }

        // Keyset paging: strictly after the cursor's (created at, ID), newest first.
        // Guid.CompareTo is translated to a uuid comparison.
        if (criteria.After is { } after)
        {
            var afterId = after.MerchantId;
            query = query.Where(m =>
                m.CreatedAtUtc < after.CreatedAtUtc
                || (m.CreatedAtUtc == after.CreatedAtUtc && m.Id.CompareTo(afterId) < 0));
        }

        var merchants = await query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ThenByDescending(m => m.Id)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return merchants.Select(MerchantDto.FromDomain).ToArray();
    }

    public async Task<bool> SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            _dbContext.ChangeTracker.Clear();
            return false;
        }
    }

    // The search text is matched literally: escape LIKE wildcards and the escape character itself.
    private static string EscapeLikePattern(string value) =>
        value.Replace(@"\", @"\\", StringComparison.Ordinal)
            .Replace("%", @"\%", StringComparison.Ordinal)
            .Replace("_", @"\_", StringComparison.Ordinal);
}

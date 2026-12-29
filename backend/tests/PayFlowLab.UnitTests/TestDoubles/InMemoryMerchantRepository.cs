using PayFlowLab.Application.Merchants;
using PayFlowLab.Application.Merchants.Abstractions;
using PayFlowLab.Application.Merchants.ListMerchants;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.UnitTests.TestDoubles;

/// <summary>In-memory <see cref="IMerchantRepository"/> with the same ordering and filtering rules as the EF one.</summary>
public sealed class InMemoryMerchantRepository : IMerchantRepository
{
    private readonly Dictionary<Guid, Merchant> _merchants = [];

    /// <summary>When set, the next <see cref="SaveChangesAsync"/> reports a concurrent change.</summary>
    public bool SimulateConcurrencyConflict { get; set; }

    public int SaveCount { get; private set; }

    public IReadOnlyCollection<Merchant> All => _merchants.Values;

    public Task AddAsync(Merchant merchant, CancellationToken cancellationToken)
    {
        _merchants.Add(merchant.Id, merchant);
        SaveCount++;
        return Task.CompletedTask;
    }

    public Task<Merchant?> GetForUpdateAsync(Guid merchantId, CancellationToken cancellationToken) =>
        Task.FromResult(_merchants.GetValueOrDefault(merchantId));

    public Task<MerchantDto?> GetAsync(Guid merchantId, CancellationToken cancellationToken) =>
        Task.FromResult(_merchants.TryGetValue(merchantId, out var m) ? MerchantDto.FromDomain(m) : null);

    public Task<IReadOnlyList<MerchantDto>> ListAsync(
        MerchantListCriteria criteria,
        int limit,
        CancellationToken cancellationToken)
    {
        IEnumerable<Merchant> query = _merchants.Values;

        if (criteria.Status is { } status)
        {
            query = query.Where(m => m.Status == status);
        }

        if (criteria.MerchantId is { } id)
        {
            query = query.Where(m => m.Id == id);
        }

        if (criteria.NameContains is { } name)
        {
            query = query.Where(m => m.Name.Contains(name, StringComparison.OrdinalIgnoreCase));
        }

        if (criteria.After is { } after)
        {
            query = query.Where(m =>
                m.CreatedAtUtc < after.CreatedAtUtc
                || (m.CreatedAtUtc == after.CreatedAtUtc && m.Id.CompareTo(after.MerchantId) < 0));
        }

        IReadOnlyList<MerchantDto> page = query
            .OrderByDescending(m => m.CreatedAtUtc)
            .ThenByDescending(m => m.Id)
            .Take(limit)
            .Select(MerchantDto.FromDomain)
            .ToArray();

        return Task.FromResult(page);
    }

    public Task<bool> SaveChangesAsync(CancellationToken cancellationToken)
    {
        if (SimulateConcurrencyConflict)
        {
            SimulateConcurrencyConflict = false;
            return Task.FromResult(false);
        }

        SaveCount++;
        return Task.FromResult(true);
    }
}

using PayFlowLab.Application.Merchants.ListMerchants;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants.Abstractions;

/// <summary>Merchants module persistence. Internal to the module: other modules use the contracts.</summary>
public interface IMerchantRepository
{
    /// <summary>Adds and saves a new merchant.</summary>
    Task AddAsync(Merchant merchant, CancellationToken cancellationToken);

    /// <summary>Loads a merchant for changing it; save with <see cref="SaveChangesAsync"/>.</summary>
    Task<Merchant?> GetForUpdateAsync(Guid merchantId, CancellationToken cancellationToken);

    Task<MerchantDto?> GetAsync(Guid merchantId, CancellationToken cancellationToken);

    /// <summary>
    /// Merchants matching the criteria, newest first (created at, then ID, both descending), starting
    /// after the criteria's cursor. Returns at most <paramref name="limit"/> items.
    /// </summary>
    Task<IReadOnlyList<MerchantDto>> ListAsync(MerchantListCriteria criteria, int limit, CancellationToken cancellationToken);

    /// <summary>Saves changes to loaded merchants. Returns false if a merchant was changed concurrently.</summary>
    Task<bool> SaveChangesAsync(CancellationToken cancellationToken);
}

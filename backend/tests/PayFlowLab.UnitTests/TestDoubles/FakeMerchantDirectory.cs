using PayFlowLab.Application.Merchants.Contracts;

namespace PayFlowLab.UnitTests.TestDoubles;

/// <summary>
/// In-memory <see cref="IMerchantDirectory"/>. By default every merchant ID is known and active, so tests
/// that aren't about merchants don't need to register any. Register merchants or switch the default to test
/// unknown and suspended merchants.
/// </summary>
public sealed class FakeMerchantDirectory : IMerchantDirectory
{
    private readonly Dictionary<string, MerchantSnapshot> _merchants = new(StringComparer.Ordinal);

    /// <summary>When true, IDs that weren't registered are returned as active merchants.</summary>
    public bool TreatUnknownAsActive { get; set; } = true;

    public void Add(string merchantId, bool isActive) =>
        _merchants[merchantId] = new MerchantSnapshot(Guid.NewGuid(), $"Merchant {merchantId}", isActive, "EUR");

    public Task<MerchantSnapshot?> FindAsync(string merchantId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (_merchants.TryGetValue(merchantId, out var merchant))
        {
            return Task.FromResult<MerchantSnapshot?>(merchant);
        }

        return Task.FromResult(TreatUnknownAsActive
            ? new MerchantSnapshot(Guid.NewGuid(), $"Merchant {merchantId}", true, "EUR")
            : null);
    }
}

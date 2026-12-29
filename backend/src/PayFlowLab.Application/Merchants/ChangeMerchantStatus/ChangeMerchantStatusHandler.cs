using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants.Abstractions;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants.ChangeMerchantStatus;

public interface IChangeMerchantStatusHandler
{
    Task<Result<MerchantDto>> HandleAsync(Guid merchantId, MerchantStatus target, CancellationToken cancellationToken);
}

/// <summary>
/// Suspends or reactivates a merchant. Idempotent: asking for the current status returns the merchant unchanged.
/// </summary>
public sealed class ChangeMerchantStatusHandler : IChangeMerchantStatusHandler
{
    private readonly IMerchantRepository _repository;
    private readonly TimeProvider _timeProvider;

    public ChangeMerchantStatusHandler(IMerchantRepository repository, TimeProvider timeProvider)
    {
        _repository = repository;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MerchantDto>> HandleAsync(
        Guid merchantId,
        MerchantStatus target,
        CancellationToken cancellationToken)
    {
        if (!Enum.IsDefined(target))
        {
            throw new ArgumentOutOfRangeException(nameof(target), target, "Unknown merchant status.");
        }

        var merchant = await _repository.GetForUpdateAsync(merchantId, cancellationToken);
        if (merchant is null)
        {
            return MerchantErrors.NotFound(merchantId);
        }

        if (merchant.Status == target)
        {
            return MerchantDto.FromDomain(merchant);
        }

        var now = _timeProvider.GetUtcNowMicroseconds();
        if (target == MerchantStatus.Suspended)
        {
            merchant.Suspend(now);
        }
        else
        {
            merchant.Activate(now);
        }

        if (!await _repository.SaveChangesAsync(cancellationToken))
        {
            return MerchantErrors.ConcurrentChange(merchantId);
        }

        return MerchantDto.FromDomain(merchant);
    }
}

using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants.Abstractions;

namespace PayFlowLab.Application.Merchants.UpdateMerchant;

public interface IUpdateMerchantHandler
{
    Task<Result<MerchantDto>> HandleAsync(Guid merchantId, MerchantDetails details, CancellationToken cancellationToken);
}

/// <summary>Replaces a merchant's editable fields. The ID and status don't change.</summary>
public sealed class UpdateMerchantHandler : IUpdateMerchantHandler
{
    private readonly IMerchantRepository _repository;
    private readonly MerchantDetailsValidator _validator;
    private readonly TimeProvider _timeProvider;

    public UpdateMerchantHandler(
        IMerchantRepository repository,
        MerchantDetailsValidator validator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MerchantDto>> HandleAsync(
        Guid merchantId,
        MerchantDetails details,
        CancellationToken cancellationToken)
    {
        var validation = _validator.Validate(details);
        if (!validation.IsSuccess)
        {
            return validation.Error;
        }

        var merchant = await _repository.GetForUpdateAsync(merchantId, cancellationToken);
        if (merchant is null)
        {
            return MerchantErrors.NotFound(merchantId);
        }

        var valid = validation.Value;
        merchant.Update(
            valid.Name, valid.CountryCode, valid.DefaultCurrency, valid.MerchantCategoryCode,
            _timeProvider.GetUtcNowMicroseconds());

        if (!await _repository.SaveChangesAsync(cancellationToken))
        {
            return MerchantErrors.ConcurrentChange(merchantId);
        }

        return MerchantDto.FromDomain(merchant);
    }
}

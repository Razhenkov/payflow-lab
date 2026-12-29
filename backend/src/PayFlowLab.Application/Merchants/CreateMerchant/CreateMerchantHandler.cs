using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants.Abstractions;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants.CreateMerchant;

public interface ICreateMerchantHandler
{
    Task<Result<MerchantDto>> HandleAsync(MerchantDetails details, CancellationToken cancellationToken);
}

/// <summary>Creates a fictional merchant with a server-generated ID. New merchants are active.</summary>
public sealed class CreateMerchantHandler : ICreateMerchantHandler
{
    private readonly IMerchantRepository _repository;
    private readonly MerchantDetailsValidator _validator;
    private readonly TimeProvider _timeProvider;

    public CreateMerchantHandler(
        IMerchantRepository repository,
        MerchantDetailsValidator validator,
        TimeProvider timeProvider)
    {
        _repository = repository;
        _validator = validator;
        _timeProvider = timeProvider;
    }

    public async Task<Result<MerchantDto>> HandleAsync(MerchantDetails details, CancellationToken cancellationToken)
    {
        var validation = _validator.Validate(details);
        if (!validation.IsSuccess)
        {
            return validation.Error;
        }

        var valid = validation.Value;
        var merchant = Merchant.Create(
            valid.Name, valid.CountryCode, valid.DefaultCurrency, valid.MerchantCategoryCode,
            _timeProvider.GetUtcNowMicroseconds());

        await _repository.AddAsync(merchant, cancellationToken);

        return MerchantDto.FromDomain(merchant);
    }
}

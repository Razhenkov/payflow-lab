using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants.Abstractions;

namespace PayFlowLab.Application.Merchants.GetMerchant;

public interface IGetMerchantHandler
{
    Task<Result<MerchantDto>> HandleAsync(Guid merchantId, CancellationToken cancellationToken);
}

public sealed class GetMerchantHandler : IGetMerchantHandler
{
    private readonly IMerchantRepository _repository;

    public GetMerchantHandler(IMerchantRepository repository)
    {
        _repository = repository;
    }

    public async Task<Result<MerchantDto>> HandleAsync(Guid merchantId, CancellationToken cancellationToken)
    {
        var merchant = await _repository.GetAsync(merchantId, cancellationToken);

        return merchant is null ? MerchantErrors.NotFound(merchantId) : merchant;
    }
}

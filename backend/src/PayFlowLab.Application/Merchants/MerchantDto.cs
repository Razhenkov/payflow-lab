using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants;

/// <summary>A fictional merchant as returned by the API.</summary>
public sealed record MerchantDto(
    Guid MerchantId,
    string Name,
    string CountryCode,
    string DefaultCurrency,
    string? MerchantCategoryCode,
    MerchantStatus Status,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static MerchantDto FromDomain(Merchant merchant)
    {
        ArgumentNullException.ThrowIfNull(merchant);

        return new MerchantDto(
            merchant.Id,
            merchant.Name,
            merchant.CountryCode,
            merchant.DefaultCurrency.Code,
            merchant.MerchantCategoryCode,
            merchant.Status,
            merchant.CreatedAtUtc,
            merchant.UpdatedAtUtc);
    }
}

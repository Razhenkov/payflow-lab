using PayFlowLab.Application.Common;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants;

/// <summary>The editable merchant fields, exactly as received. Shared by create and update.</summary>
public sealed record MerchantDetails(
    string? Name,
    string? CountryCode,
    string? DefaultCurrency,
    string? MerchantCategoryCode);

/// <summary>Merchant details after validation, ready for the domain model.</summary>
public sealed record ValidMerchantDetails(
    string Name,
    string CountryCode,
    Currency DefaultCurrency,
    string? MerchantCategoryCode);

/// <summary>Validates <see cref="MerchantDetails"/>. Field keys are the JSON property names.</summary>
public sealed class MerchantDetailsValidator
{
    public Result<ValidMerchantDetails> Validate(MerchantDetails details)
    {
        ArgumentNullException.ThrowIfNull(details);

        var errors = new Dictionary<string, string[]>();

        if (!Merchant.IsValidName(details.Name))
        {
            errors["name"] = [$"name is required and must be at most {Merchant.MaxNameLength} characters."];
        }

        if (!Merchant.IsValidCountryCode(details.CountryCode?.Trim()))
        {
            errors["countryCode"] = ["countryCode must be a two-letter ISO 3166-1 alpha-2 code, e.g. BG or DE."];
        }

        if (!Currency.IsSupported(details.DefaultCurrency))
        {
            errors["defaultCurrency"] = [$"defaultCurrency must be one of: {string.Join(", ", Currency.Supported)}."];
        }

        var category = string.IsNullOrWhiteSpace(details.MerchantCategoryCode)
            ? null
            : details.MerchantCategoryCode.Trim();
        if (category is not null && !Merchant.IsValidMerchantCategoryCode(category))
        {
            errors["merchantCategoryCode"] = ["merchantCategoryCode must be exactly four digits."];
        }

        if (errors.Count > 0)
        {
            return Error.Validation(errors);
        }

        return new ValidMerchantDetails(
            details.Name!.Trim(),
            details.CountryCode!.Trim().ToUpperInvariant(),
            Currency.Create(details.DefaultCurrency!),
            category);
    }
}

using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Merchants;

/// <summary>
/// A fictional merchant that accepts simulated payments. Merchants are never deleted (transactions
/// reference them); they are suspended instead.
/// </summary>
public sealed class Merchant
{
    public const int MaxNameLength = 100;

    public Guid Id { get; }
    public string Name { get; private set; }
    public string CountryCode { get; private set; }
    public Currency DefaultCurrency { get; private set; }
    public string? MerchantCategoryCode { get; private set; }
    public MerchantStatus Status { get; private set; }
    public DateTime CreatedAtUtc { get; }
    public DateTime UpdatedAtUtc { get; private set; }

    public bool IsActive => Status == MerchantStatus.Active;

    /// <summary>For persistence frameworks only; state is restored from storage.</summary>
    private Merchant()
    {
        Name = null!;
        CountryCode = null!;
        DefaultCurrency = null!;
    }

    private Merchant(Guid id, DateTime nowUtc)
    {
        Id = id;
        Name = null!;
        CountryCode = null!;
        DefaultCurrency = null!;
        Status = MerchantStatus.Active;
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    public static Merchant Create(
        string name,
        string countryCode,
        Currency defaultCurrency,
        string? merchantCategoryCode,
        DateTime nowUtc) =>
        CreateWithId(Guid.CreateVersion7(new DateTimeOffset(EnsureUtc(nowUtc))), name, countryCode,
            defaultCurrency, merchantCategoryCode, nowUtc);

    /// <summary>
    /// Creates a merchant with a known ID. For predictable development and test data only;
    /// regular creation uses <see cref="Create"/>.
    /// </summary>
    public static Merchant CreateWithId(
        Guid id,
        string name,
        string countryCode,
        Currency defaultCurrency,
        string? merchantCategoryCode,
        DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        if (id == Guid.Empty)
        {
            throw new DomainException("Merchant ID is required.");
        }

        var merchant = new Merchant(id, nowUtc);
        merchant.SetDetails(name, countryCode, defaultCurrency, merchantCategoryCode);
        return merchant;
    }

    public void Update(
        string name,
        string countryCode,
        Currency defaultCurrency,
        string? merchantCategoryCode,
        DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        SetDetails(name, countryCode, defaultCurrency, merchantCategoryCode);
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>Suspends the merchant. Suspending a suspended merchant changes nothing.</summary>
    public void Suspend(DateTime nowUtc) => ChangeStatus(MerchantStatus.Suspended, nowUtc);

    /// <summary>Reactivates the merchant. Activating an active merchant changes nothing.</summary>
    public void Activate(DateTime nowUtc) => ChangeStatus(MerchantStatus.Active, nowUtc);

    public static bool IsValidName(string? value) =>
        !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= MaxNameLength;

    /// <summary>ISO 3166-1 alpha-2 format: exactly two letters A-Z (case-insensitive on input).</summary>
    public static bool IsValidCountryCode(string? value) =>
        value is { Length: 2 } && value.All(char.IsAsciiLetter);

    /// <summary>Exactly four digits (a fictional merchant category code for simulation).</summary>
    public static bool IsValidMerchantCategoryCode(string? value) =>
        value is { Length: 4 } && value.All(char.IsAsciiDigit);

    private void ChangeStatus(MerchantStatus target, DateTime nowUtc)
    {
        EnsureUtc(nowUtc);
        if (Status == target)
        {
            return;
        }

        Status = target;
        UpdatedAtUtc = nowUtc;
    }

    private void SetDetails(string name, string countryCode, Currency defaultCurrency, string? merchantCategoryCode)
    {
        ArgumentNullException.ThrowIfNull(defaultCurrency);

        if (!IsValidName(name))
        {
            throw new DomainException($"Merchant name is required and must be at most {MaxNameLength} characters.");
        }

        if (!IsValidCountryCode(countryCode))
        {
            throw new DomainException("Country code must be two letters (ISO 3166-1 alpha-2).");
        }

        var category = string.IsNullOrWhiteSpace(merchantCategoryCode) ? null : merchantCategoryCode.Trim();
        if (category is not null && !IsValidMerchantCategoryCode(category))
        {
            throw new DomainException("Merchant category code must be exactly four digits.");
        }

        Name = name.Trim();
        CountryCode = countryCode.ToUpperInvariant();
        DefaultCurrency = defaultCurrency;
        MerchantCategoryCode = category;
    }

    private static DateTime EnsureUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : throw new DomainException("Timestamps must be in UTC.");
}

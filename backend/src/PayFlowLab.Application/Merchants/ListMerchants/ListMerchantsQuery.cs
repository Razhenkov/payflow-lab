using PayFlowLab.Domain.Merchants;

namespace PayFlowLab.Application.Merchants.ListMerchants;

/// <summary>
/// Raw, unvalidated list parameters exactly as received (query string values). Empty values mean "not given".
/// </summary>
public sealed record ListMerchantsQuery
{
    public string? Cursor { get; init; }
    public string? PageSize { get; init; }
    public string? Status { get; init; }
    public string? Search { get; init; }
}

/// <summary>Validated filters and cursor paging for the merchant list. Always newest first.</summary>
public sealed record MerchantListCriteria
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
    public const int MaxSearchLength = 100;

    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Continue after this position; null for the first page.</summary>
    public MerchantListCursor? After { get; init; }

    public MerchantStatus? Status { get; init; }

    /// <summary>Case-insensitive substring of the name. Null when not searching by name.</summary>
    public string? NameContains { get; init; }

    /// <summary>Exact merchant ID, used when the search text is a GUID.</summary>
    public Guid? MerchantId { get; init; }
}

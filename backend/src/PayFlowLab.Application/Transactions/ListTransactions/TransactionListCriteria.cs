using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions.ListTransactions;

public enum TransactionSortField
{
    CreatedAt = 1,
    Amount = 2
}

public enum SortDirection
{
    Ascending = 1,
    Descending = 2
}

/// <summary>
/// Validated filters, sorting and cursor paging for the transaction list. All filters are optional and combined
/// with AND. <see cref="CreatedFromUtc"/> is inclusive and <see cref="CreatedToUtc"/> exclusive.
/// </summary>
public sealed record TransactionListCriteria
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;

    public int PageSize { get; init; } = DefaultPageSize;

    /// <summary>Continue after this position; null for the first page. Always matches the sort below.</summary>
    public TransactionListCursor? After { get; init; }

    public string? MerchantId { get; init; }
    public string? TerminalId { get; init; }

    /// <summary>Matches any of these statuses. Empty means no status filter.</summary>
    public IReadOnlyList<TransactionStatus> Statuses { get; init; } = [];

    public TransactionType? Type { get; init; }
    public ProcessingOutcome? ProcessingOutcome { get; init; }
    public Currency? Currency { get; init; }
    public string? MerchantReference { get; init; }
    public DateTime? CreatedFromUtc { get; init; }
    public DateTime? CreatedToUtc { get; init; }
    public decimal? MinAmount { get; init; }
    public decimal? MaxAmount { get; init; }

    public TransactionSortField SortBy { get; init; } = TransactionSortField.CreatedAt;
    public SortDirection SortDirection { get; init; } = SortDirection.Descending;
}

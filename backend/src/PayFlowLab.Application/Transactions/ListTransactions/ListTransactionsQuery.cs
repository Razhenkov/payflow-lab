namespace PayFlowLab.Application.Transactions.ListTransactions;

/// <summary>
/// Raw, unvalidated list parameters exactly as received (query string values).
/// <see cref="ListTransactionsValidator"/> turns them into <see cref="TransactionListCriteria"/>.
/// Empty values mean "not given".
/// </summary>
public sealed record ListTransactionsQuery
{
    public string? Cursor { get; init; }
    public string? PageSize { get; init; }
    public string? MerchantId { get; init; }
    public string? TerminalId { get; init; }
    public IReadOnlyList<string>? Status { get; init; }
    public string? Type { get; init; }
    public string? ProcessingOutcome { get; init; }
    public string? Currency { get; init; }
    public string? MerchantReference { get; init; }
    public string? CreatedFrom { get; init; }
    public string? CreatedTo { get; init; }
    public string? MinAmount { get; init; }
    public string? MaxAmount { get; init; }
    public string? SortBy { get; init; }
    public string? SortDirection { get; init; }
}

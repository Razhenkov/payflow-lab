using System.ComponentModel;
using Microsoft.AspNetCore.Mvc;
using PayFlowLab.Application.Transactions.ListTransactions;

namespace PayFlowLab.Api.Endpoints.Contracts;

/// <summary>
/// Query parameters for listing simulated transactions. Everything is bound as text so that invalid values
/// are reported as validation errors by the Application layer instead of binding failures.
/// </summary>
public sealed record ListTransactionsRequest(
    [property: FromQuery(Name = "pageSize")]
    [property: Description("Items per page, 1-100. Default 20.")]
    string? PageSize,
    [property: FromQuery(Name = "cursor")]
    [property: Description("Opaque position token: the nextCursor of the previous page. Omit for the first page. Use the same sortBy and sortDirection on every page.")]
    string? Cursor,
    [property: FromQuery(Name = "merchantId")]
    [property: Description("Exact merchant identifier.")]
    string? MerchantId,
    [property: FromQuery(Name = "terminalId")]
    [property: Description("Exact terminal identifier.")]
    string? TerminalId,
    [property: FromQuery(Name = "status")]
    [property: Description("Transaction status; repeat to match any of several (Pending, Approved, Declined, Failed, TimedOut).")]
    string[]? Status,
    [property: FromQuery(Name = "type")]
    [property: Description("Transaction type (Purchase).")]
    string? Type,
    [property: FromQuery(Name = "processingOutcome")]
    [property: Description("Technical outcome (NotProcessed, Completed, CommunicationError, Timeout).")]
    string? ProcessingOutcome,
    [property: FromQuery(Name = "currency")]
    [property: Description("ISO 4217 currency code: EUR, USD or GBP.")]
    string? Currency,
    [property: FromQuery(Name = "merchantReference")]
    [property: Description("Exact merchant reference, up to 64 characters.")]
    string? MerchantReference,
    [property: FromQuery(Name = "createdFrom")]
    [property: Description("Created at or after (inclusive). ISO 8601 with 'Z' or an offset, e.g. 2026-12-18T00:00:00Z; URL-encode '+' as %2B.")]
    string? CreatedFrom,
    [property: FromQuery(Name = "createdTo")]
    [property: Description("Created before (exclusive). Same format as createdFrom; must be later than it.")]
    string? CreatedTo,
    [property: FromQuery(Name = "minAmount")]
    [property: Description("Minimum amount (inclusive), > 0, at most 2 decimal places. Compares numbers only; combine with currency.")]
    string? MinAmount,
    [property: FromQuery(Name = "maxAmount")]
    [property: Description("Maximum amount (inclusive), > 0, at most 2 decimal places; must be >= minAmount.")]
    string? MaxAmount,
    [property: FromQuery(Name = "sortBy")]
    [property: Description("Sort field: createdAt (default) or amount.")]
    string? SortBy,
    [property: FromQuery(Name = "sortDirection")]
    [property: Description("Sort direction: desc (default) or asc.")]
    string? SortDirection)
{
    public ListTransactionsQuery ToQuery() => new()
    {
        PageSize = PageSize,
        Cursor = Cursor,
        MerchantId = MerchantId,
        TerminalId = TerminalId,
        Status = Status,
        Type = Type,
        ProcessingOutcome = ProcessingOutcome,
        Currency = Currency,
        MerchantReference = MerchantReference,
        CreatedFrom = CreatedFrom,
        CreatedTo = CreatedTo,
        MinAmount = MinAmount,
        MaxAmount = MaxAmount,
        SortBy = SortBy,
        SortDirection = SortDirection
    };
}

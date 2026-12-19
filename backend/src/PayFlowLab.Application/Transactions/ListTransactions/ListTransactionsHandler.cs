using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions.Abstractions;

namespace PayFlowLab.Application.Transactions.ListTransactions;

public interface IListTransactionsHandler
{
    Task<Result<CursorPage<TransactionSummaryDto>>> HandleAsync(
        ListTransactionsQuery query,
        CancellationToken cancellationToken);
}

public sealed class ListTransactionsHandler : IListTransactionsHandler
{
    private readonly ListTransactionsValidator _validator;
    private readonly ITransactionRepository _repository;

    public ListTransactionsHandler(ListTransactionsValidator validator, ITransactionRepository repository)
    {
        _validator = validator;
        _repository = repository;
    }

    public async Task<Result<CursorPage<TransactionSummaryDto>>> HandleAsync(
        ListTransactionsQuery query,
        CancellationToken cancellationToken)
    {
        var validation = _validator.Validate(query);

        if (!validation.IsSuccess)
        {
            return validation.Error;
        }

        var criteria = validation.Value;

        // Ask for one extra row: if it exists there is a next page, and the cursor points after the last kept item.
        var rows = await _repository.ListAsync(criteria, criteria.PageSize + 1, cancellationToken);

        if (rows.Count <= criteria.PageSize)
        {
            return new CursorPage<TransactionSummaryDto>(rows, criteria.PageSize, NextCursor: null);
        }

        var items = rows.Take(criteria.PageSize).ToArray();
        var nextCursor = TransactionListCursor.After(items[^1], criteria.SortBy, criteria.SortDirection).Encode();

        return new CursorPage<TransactionSummaryDto>(items, criteria.PageSize, nextCursor);
    }
}

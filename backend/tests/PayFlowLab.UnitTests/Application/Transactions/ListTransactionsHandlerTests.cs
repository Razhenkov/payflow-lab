using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions.ListTransactions;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;
using PayFlowLab.UnitTests.TestDoubles;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class ListTransactionsHandlerTests
{
    private readonly InMemoryTransactionRepository _repository = new();

    private ListTransactionsHandler CreateHandler() => new(new ListTransactionsValidator(), _repository);

    private async Task<Transaction> SeedAsync(DateTime createdAtUtc, string merchantId = "MERCH-LIST")
    {
        var transaction = Transaction.CreatePurchase(
            merchantId, "TERM-0001",
            Money.Create(12.34m, Currency.Create("EUR")),
            MaskedPan.FromPan(TestData.SimulatorPan),
            "ORDER-1", null, "fp", createdAtUtc);
        await _repository.AddOrGetExistingAsync(transaction, CancellationToken.None);
        return transaction;
    }

    [Fact]
    public async Task InvalidQuery_ReturnsValidationError_WithoutQueryingRepository()
    {
        var result = await CreateHandler().HandleAsync(
            new ListTransactionsQuery { PageSize = "500" }, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.Validation, result.Error.Type);
        Assert.Contains("pageSize", result.Error.FieldErrors!.Keys);
        Assert.Null(_repository.LastListCriteria);
    }

    [Fact]
    public async Task ValidQuery_PassesCriteria_AndAsksForOneExtraRow()
    {
        var transaction = await SeedAsync(TestData.Now);

        var result = await CreateHandler().HandleAsync(
            new ListTransactionsQuery { MerchantId = "MERCH-LIST", PageSize = "5" }, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("MERCH-LIST", _repository.LastListCriteria?.MerchantId);
        Assert.Equal(6, _repository.LastListLimit);
        Assert.Equal(5, result.Value.PageSize);

        var item = Assert.Single(result.Value.Items);
        Assert.Equal(transaction.Id, item.Id);
        Assert.Equal("999999******7893", item.MaskedPan);
        Assert.Equal(12.34m, item.Amount);
        Assert.Equal("EUR", item.Currency);
        Assert.Null(item.AcquirerResponseCode);
        Assert.True(item.Simulated);
    }

    [Fact]
    public async Task LastPage_HasNoNextCursor()
    {
        await SeedAsync(TestData.Now);
        await SeedAsync(TestData.Now.AddMinutes(1));

        var result = await CreateHandler().HandleAsync(
            new ListTransactionsQuery { PageSize = "2" }, CancellationToken.None);

        Assert.Equal(2, result.Value!.Items.Count);
        Assert.Null(result.Value.NextCursor);
        Assert.False(result.Value.HasMore);
    }

    [Fact]
    public async Task FollowingNextCursor_ReadsEveryItemOnce_InOrder()
    {
        var seeded = new List<Transaction>();
        for (var i = 0; i < 5; i++)
        {
            seeded.Add(await SeedAsync(TestData.Now.AddMinutes(i)));
        }

        var expected = seeded.OrderByDescending(t => t.CreatedAtUtc).Select(t => t.Id).ToArray();
        var handler = CreateHandler();
        var read = new List<Guid>();
        string? cursor = null;
        var pages = 0;

        do
        {
            var result = await handler.HandleAsync(
                new ListTransactionsQuery { PageSize = "2", Cursor = cursor }, CancellationToken.None);
            Assert.True(result.IsSuccess);
            read.AddRange(result.Value.Items.Select(i => i.Id));
            Assert.Equal(result.Value.NextCursor is not null, result.Value.HasMore);
            cursor = result.Value.NextCursor;
            pages++;
        }
        while (cursor is not null);

        Assert.Equal(expected, read);
        Assert.Equal(3, pages);
    }

    [Fact]
    public async Task NextCursor_PointsAfterLastReturnedItem()
    {
        await SeedAsync(TestData.Now);
        await SeedAsync(TestData.Now.AddMinutes(1));
        await SeedAsync(TestData.Now.AddMinutes(2));

        var result = await CreateHandler().HandleAsync(
            new ListTransactionsQuery { PageSize = "2" }, CancellationToken.None);

        Assert.True(TransactionListCursor.TryDecode(result.Value!.NextCursor!, out var cursor));
        var last = result.Value.Items[^1];
        Assert.Equal(last.Id, cursor!.Id);
        Assert.Equal(last.CreatedAtUtc, cursor.CreatedAtUtc);
        Assert.Equal(last.Amount, cursor.Amount);
        Assert.Equal(TransactionSortField.CreatedAt, cursor.SortBy);
        Assert.Equal(SortDirection.Descending, cursor.SortDirection);
    }
}

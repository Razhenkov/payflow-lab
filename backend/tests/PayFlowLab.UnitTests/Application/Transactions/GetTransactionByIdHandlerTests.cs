using PayFlowLab.Application.Common;
using PayFlowLab.Application.Transactions.GetTransactionById;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;
using PayFlowLab.UnitTests.TestDoubles;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class GetTransactionByIdHandlerTests
{
    private readonly InMemoryTransactionRepository _repository = new();

    [Fact]
    public async Task ExistingTransaction_ReturnsDto()
    {
        var transaction = Transaction.CreatePurchase(
            "MERCH-001", "TERM-0001",
            Money.Create(10m, Currency.Create("USD")),
            MaskedPan.FromPan(TestData.SimulatorPan),
            null, null, "fp", TestData.Now);
        await _repository.AddOrGetExistingAsync(transaction, CancellationToken.None);

        var result = await new GetTransactionByIdHandler(_repository)
            .HandleAsync(transaction.Id, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(transaction.Id, result.Value.Id);
        Assert.Equal(TransactionStatus.Pending, result.Value.Status);
    }

    [Fact]
    public async Task UnknownTransaction_ReturnsNotFound()
    {
        var result = await new GetTransactionByIdHandler(_repository)
            .HandleAsync(Guid.NewGuid(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal(ErrorType.NotFound, result.Error.Type);
    }
}

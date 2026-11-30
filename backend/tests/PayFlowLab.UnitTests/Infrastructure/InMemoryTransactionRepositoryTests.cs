using PayFlowLab.Domain.Transactions;
using PayFlowLab.Infrastructure.Transactions;

namespace PayFlowLab.UnitTests.Infrastructure;

public class InMemoryTransactionRepositoryTests
{
    private readonly InMemoryTransactionRepository _repository = new();

    private static Transaction Create(string merchantId = "MERCH-001", string? key = null) =>
        Transaction.CreatePurchase(
            merchantId, "TERM-0001",
            Money.Create(10m, Currency.Create("EUR")),
            MaskedPan.FromPan(TestData.SimulatorPan),
            null, key, "fp", TestData.Now);

    [Fact]
    public async Task AddWithoutKey_StoresTransaction()
    {
        var transaction = Create();

        var existing = await _repository.AddOrGetExistingAsync(transaction, CancellationToken.None);

        Assert.Null(existing);
        Assert.Same(transaction, await _repository.GetByIdAsync(transaction.Id, CancellationToken.None));
    }

    [Fact]
    public async Task AddWithUsedKey_ReturnsExistingAndDoesNotStoreNew()
    {
        var first = Create(key: "k");
        var second = Create(key: "k");

        await _repository.AddOrGetExistingAsync(first, CancellationToken.None);
        var existing = await _repository.AddOrGetExistingAsync(second, CancellationToken.None);

        Assert.Same(first, existing);
        Assert.Null(await _repository.GetByIdAsync(second.Id, CancellationToken.None));
    }

    [Fact]
    public async Task SameKeyForDifferentMerchants_DoesNotCollide()
    {
        await _repository.AddOrGetExistingAsync(Create("MERCH-001", "k"), CancellationToken.None);

        var existing = await _repository.AddOrGetExistingAsync(Create("MERCH-002", "k"), CancellationToken.None);

        Assert.Null(existing);
    }

    [Fact]
    public async Task ConcurrentAddsWithSameKey_StoreExactlyOne()
    {
        var candidates = Enumerable.Range(0, 64).Select(_ => Create(key: "race")).ToArray();
        using var start = new ManualResetEventSlim();

        var tasks = candidates
            .Select(c => Task.Run(async () =>
            {
                start.Wait();
                return await _repository.AddOrGetExistingAsync(c, CancellationToken.None);
            }))
            .ToArray();
        start.Set();
        var results = await Task.WhenAll(tasks);

        var winners = results.Count(r => r is null);
        Assert.Equal(1, winners);

        var stored = new List<Transaction>();
        foreach (var candidate in candidates)
        {
            if (await _repository.GetByIdAsync(candidate.Id, CancellationToken.None) is { } t)
            {
                stored.Add(t);
            }
        }

        var winner = Assert.Single(stored);
        Assert.All(results.Where(r => r is not null), r => Assert.Same(winner, r));
    }

    [Fact]
    public async Task Update_UnknownTransaction_Throws()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => _repository.UpdateAsync(Create(), CancellationToken.None));
    }
}

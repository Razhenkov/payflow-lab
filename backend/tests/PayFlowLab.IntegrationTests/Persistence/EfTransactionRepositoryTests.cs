using Microsoft.EntityFrameworkCore;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;
using PayFlowLab.Infrastructure.Transactions;
using PayFlowLab.IntegrationTests.Infrastructure;

namespace PayFlowLab.IntegrationTests.Persistence;

public class EfTransactionRepositoryTests
{
    // Fictional, Luhn-valid, simulator BIN 999999.
    private const string SimulatorPan = "9999991234567893";

    private static readonly DateTime Now = new(2026, 11, 30, 10, 0, 0, DateTimeKind.Utc);

    private static Transaction NewPurchase(string? idempotencyKey = null, string merchantId = "MERCH-REPO") =>
        Transaction.CreatePurchase(
            merchantId,
            "TERM-0001",
            Money.Create(42.10m, Currency.Create("GBP")),
            MaskedPan.FromPan(SimulatorPan),
            "ORDER-REPO",
            idempotencyKey,
            new string('A', 64),
            Now);

    [Fact]
    public async Task AddThenUpdate_RoundTripsAllFieldsAndEventOrder()
    {
        var transaction = NewPurchase(Guid.NewGuid().ToString());

        await using (var writeContext = await PostgresDatabase.CreateDbContextAsync())
        {
            var repository = new EfTransactionRepository(writeContext);
            Assert.Null(await repository.AddOrGetExistingAsync(transaction, CancellationToken.None));

            transaction.MarkAuthorizationRequested(Now.AddSeconds(1));
            transaction.ApplyAcquirerResponse(
                new AcquirerResponse("00", "Approved (simulated)", "AUTH01"), approved: true, Now.AddSeconds(2));
            await repository.UpdateAsync(transaction, CancellationToken.None);
        }

        await using var readContext = await PostgresDatabase.CreateDbContextAsync();
        var loaded = await new EfTransactionRepository(readContext).GetByIdAsync(transaction.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(TransactionType.Purchase, loaded.Type);
        Assert.Equal(TransactionStatus.Approved, loaded.Status);
        Assert.Equal(ProcessingOutcome.Completed, loaded.ProcessingOutcome);
        Assert.Equal(42.10m, loaded.Amount.Amount);
        Assert.Equal("GBP", loaded.Amount.Currency.Code);
        Assert.Equal("MERCH-REPO", loaded.MerchantId);
        Assert.Equal("TERM-0001", loaded.TerminalId);
        Assert.Equal("999999******7893", loaded.MaskedPan.Value);
        Assert.Equal("ORDER-REPO", loaded.MerchantReference);
        Assert.Equal(transaction.IdempotencyKey, loaded.IdempotencyKey);
        Assert.Equal(transaction.RequestFingerprint, loaded.RequestFingerprint);
        Assert.Equal(new AcquirerResponse("00", "Approved (simulated)", "AUTH01"), loaded.AcquirerResponse);
        Assert.Equal(Now, loaded.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, loaded.CreatedAtUtc.Kind);
        Assert.Equal(Now.AddSeconds(2), loaded.CompletedAtUtc);

        Assert.Equal(transaction.Events, loaded.Events);
        Assert.Equal([1, 2, 3, 4], loaded.Events.Select(e => e.Sequence));
        Assert.Equal(
            [
                TransactionEventType.TransactionCreated,
                TransactionEventType.AuthorizationRequested,
                TransactionEventType.AcquirerResponseReceived,
                TransactionEventType.TransactionApproved
            ],
            loaded.Events.Select(e => e.Type));
    }

    [Fact]
    public async Task Pending_HasNoAcquirerResponse_AndCanStillBeCompletedAfterReload()
    {
        var transaction = NewPurchase();
        await using (var context = await PostgresDatabase.CreateDbContextAsync())
        {
            await new EfTransactionRepository(context).AddOrGetExistingAsync(transaction, CancellationToken.None);
        }

        await using var readContext = await PostgresDatabase.CreateDbContextAsync();
        var loaded = await new EfTransactionRepository(readContext).GetByIdAsync(transaction.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Equal(TransactionStatus.Pending, loaded.Status);
        Assert.Null(loaded.AcquirerResponse);
        Assert.Null(loaded.CompletedAtUtc);
        Assert.Single(loaded.Events);

        // The private "authorization requested" flag is persisted: a reloaded Pending
        // transaction still enforces the domain rules.
        Assert.Throws<InvalidTransactionStateException>(() => loaded.MarkTimedOut(Now));
    }

    [Fact]
    public async Task AuthorizationRequestedFlag_IsPersisted()
    {
        var transaction = NewPurchase();
        await using (var context = await PostgresDatabase.CreateDbContextAsync())
        {
            var repository = new EfTransactionRepository(context);
            await repository.AddOrGetExistingAsync(transaction, CancellationToken.None);
            transaction.MarkAuthorizationRequested(Now.AddSeconds(1));
            await repository.UpdateAsync(transaction, CancellationToken.None);
        }

        await using var readContext = await PostgresDatabase.CreateDbContextAsync();
        var loaded = await new EfTransactionRepository(readContext).GetByIdAsync(transaction.Id, CancellationToken.None);

        Assert.NotNull(loaded);
        Assert.Throws<InvalidTransactionStateException>(() => loaded.MarkAuthorizationRequested(Now.AddSeconds(2)));
    }

    [Fact]
    public async Task SameIdempotencyKey_ReturnsExistingAndStoresNothingNew()
    {
        var key = Guid.NewGuid().ToString();
        var first = NewPurchase(key);
        var second = NewPurchase(key);

        await using (var context = await PostgresDatabase.CreateDbContextAsync())
        {
            Assert.Null(await new EfTransactionRepository(context).AddOrGetExistingAsync(first, CancellationToken.None));
        }

        await using var secondContext = await PostgresDatabase.CreateDbContextAsync();
        var existing = await new EfTransactionRepository(secondContext)
            .AddOrGetExistingAsync(second, CancellationToken.None);

        Assert.NotNull(existing);
        Assert.Equal(first.Id, existing.Id);
        Assert.False(await secondContext.Transactions.AnyAsync(t => t.Id == second.Id));
    }

    [Fact]
    public async Task SameIdempotencyKey_DifferentMerchants_AreIndependent()
    {
        var key = Guid.NewGuid().ToString();

        await using var context = await PostgresDatabase.CreateDbContextAsync();
        var repository = new EfTransactionRepository(context);

        Assert.Null(await repository.AddOrGetExistingAsync(NewPurchase(key, "MERCH-A"), CancellationToken.None));
        Assert.Null(await repository.AddOrGetExistingAsync(NewPurchase(key, "MERCH-B"), CancellationToken.None));
    }

    [Fact]
    public async Task ConcurrentAddsWithSameKey_StoreExactlyOneRow()
    {
        const int concurrency = 16;
        var key = Guid.NewGuid().ToString();
        var candidates = Enumerable.Range(0, concurrency).Select(_ => NewPurchase(key)).ToArray();
        using var start = new ManualResetEventSlim(false);

        var tasks = candidates.Select(candidate => Task.Run(async () =>
        {
            await using var context = await PostgresDatabase.CreateDbContextAsync();
            start.Wait();
            return await new EfTransactionRepository(context).AddOrGetExistingAsync(candidate, CancellationToken.None);
        })).ToArray();

        start.Set();
        var results = await Task.WhenAll(tasks);

        var winners = candidates.Where((_, i) => results[i] is null).ToArray();
        var winner = Assert.Single(winners);
        Assert.All(results.Where(r => r is not null), r => Assert.Equal(winner.Id, r!.Id));

        await using var verifyContext = await PostgresDatabase.CreateDbContextAsync();
        Assert.Equal(1, await verifyContext.Transactions.CountAsync(t => t.MerchantId == "MERCH-REPO" && t.IdempotencyKey == key));
    }

    [Fact]
    public async Task OtherDatabaseErrors_AreNotSwallowed()
    {
        var transaction = NewPurchase();
        await using (var context = await PostgresDatabase.CreateDbContextAsync())
        {
            await new EfTransactionRepository(context).AddOrGetExistingAsync(transaction, CancellationToken.None);
        }

        // Same primary key again: a unique violation that is not the idempotency index.
        await using var secondContext = await PostgresDatabase.CreateDbContextAsync();
        await Assert.ThrowsAsync<DbUpdateException>(() =>
            new EfTransactionRepository(secondContext).AddOrGetExistingAsync(transaction, CancellationToken.None));
    }

    [Fact]
    public async Task Update_OfUntrackedTransaction_Throws()
    {
        await using var context = await PostgresDatabase.CreateDbContextAsync();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            new EfTransactionRepository(context).UpdateAsync(NewPurchase(), CancellationToken.None));
    }

    [Fact]
    public async Task StoredRows_NeverContainTheFullCardNumber()
    {
        var transaction = NewPurchase();
        await using (var context = await PostgresDatabase.CreateDbContextAsync())
        {
            await new EfTransactionRepository(context).AddOrGetExistingAsync(transaction, CancellationToken.None);
        }

        await using var readContext = await PostgresDatabase.CreateDbContextAsync();
        var rows = await readContext.Database
            .SqlQuery<string>($"""
                SELECT row_to_json(t)::text AS "Value" FROM transactions t WHERE t.id = {transaction.Id}
                UNION ALL
                SELECT row_to_json(e)::text FROM transaction_events e WHERE e.transaction_id = {transaction.Id}
                """)
            .ToListAsync();

        Assert.Equal(2, rows.Count);
        Assert.All(rows, row => Assert.DoesNotContain(SimulatorPan, row));
        Assert.Contains("999999******7893", rows[0]);
    }

    [Fact]
    public async Task GetById_Unknown_ReturnsNull()
    {
        await using var context = await PostgresDatabase.CreateDbContextAsync();

        Assert.Null(await new EfTransactionRepository(context).GetByIdAsync(Guid.NewGuid(), CancellationToken.None));
    }
}

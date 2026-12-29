using Microsoft.EntityFrameworkCore;
using PayFlowLab.Application.Transactions;
using PayFlowLab.Application.Transactions.ListTransactions;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;
using PayFlowLab.Infrastructure.Persistence;
using PayFlowLab.Infrastructure.Transactions;
using PayFlowLab.IntegrationTests.Infrastructure;

namespace PayFlowLab.IntegrationTests.Persistence;

/// <summary>
/// The database is shared by all tests, so every test seeds and filters by its own random merchant ID.
/// </summary>
public class EfTransactionRepositoryListTests
{
    // Fictional, Luhn-valid, simulator BIN 999999.
    private const string SimulatorPan = "9999991234567893";

    private static readonly DateTime T0 = new(2026, 12, 1, 9, 0, 0, DateTimeKind.Utc);

    private readonly string _merchantId = Guid.NewGuid().ToString();

    private async Task<Transaction> SeedAsync(
        DateTime createdAtUtc,
        decimal amount = 10m,
        string currency = "EUR",
        TransactionStatus status = TransactionStatus.Approved,
        string terminalId = "TERM-0001",
        string? merchantReference = null)
    {
        var transaction = Transaction.CreatePurchase(
            _merchantId,
            terminalId,
            Money.Create(amount, Currency.Create(currency)),
            MaskedPan.FromPan(SimulatorPan),
            merchantReference,
            null,
            new string('A', 64),
            createdAtUtc);

        var completedAt = createdAtUtc.AddSeconds(1);
        switch (status)
        {
            case TransactionStatus.Pending:
                break;
            case TransactionStatus.Approved:
                transaction.MarkAuthorizationRequested(completedAt);
                transaction.ApplyAcquirerResponse(new AcquirerResponse("00", "Approved (simulated)", "AUTH01"), true, completedAt);
                break;
            case TransactionStatus.Declined:
                transaction.MarkAuthorizationRequested(completedAt);
                transaction.ApplyAcquirerResponse(new AcquirerResponse("51", "Declined (simulated)", null), false, completedAt);
                break;
            case TransactionStatus.TimedOut:
                transaction.MarkAuthorizationRequested(completedAt);
                transaction.MarkTimedOut(completedAt);
                break;
            case TransactionStatus.Failed:
                transaction.MarkFailed("Simulated communication error.", completedAt);
                break;
        }

        await using var context = await PostgresDatabase.CreateDbContextAsync();
        await new EfTransactionRepository(context).AddOrGetExistingAsync(transaction, CancellationToken.None);
        return transaction;
    }

    private sealed record Rows(IReadOnlyList<TransactionSummaryDto> Items);

    private async Task<Rows> ListAsync(TransactionListCriteria criteria, int limit = 100)
    {
        await using var context = await PostgresDatabase.CreateDbContextAsync();
        return new Rows(await new EfTransactionRepository(context).ListAsync(
            criteria with { MerchantId = criteria.MerchantId ?? _merchantId }, limit, CancellationToken.None));
    }

    /// <summary>Reads the whole list through cursors, <paramref name="pageSize"/> rows at a time.</summary>
    private async Task<List<Guid>> ReadAllPagesAsync(
        int pageSize, TransactionSortField sortBy = TransactionSortField.CreatedAt,
        SortDirection direction = SortDirection.Descending)
    {
        var ids = new List<Guid>();
        TransactionListCursor? after = null;

        while (true)
        {
            var rows = (await ListAsync(new TransactionListCriteria
            {
                SortBy = sortBy,
                SortDirection = direction,
                After = after
            }, pageSize)).Items;

            ids.AddRange(rows.Select(r => r.Id));
            if (rows.Count < pageSize)
            {
                return ids;
            }

            after = TransactionListCursor.After(rows[^1], sortBy, direction);
        }
    }

    [Fact]
    public async Task DefaultCriteria_ReturnsNewestFirst_WithSummaryFields()
    {
        var older = await SeedAsync(T0, 12.34m, "GBP", merchantReference: "ORDER-1");
        var newer = await SeedAsync(T0.AddMinutes(5), status: TransactionStatus.Pending);

        var page = await ListAsync(new TransactionListCriteria());

        Assert.Equal([newer.Id, older.Id], page.Items.Select(i => i.Id));

        var item = page.Items[1];
        Assert.Equal(TransactionType.Purchase, item.Type);
        Assert.Equal(TransactionStatus.Approved, item.Status);
        Assert.Equal(ProcessingOutcome.Completed, item.ProcessingOutcome);
        Assert.Equal(12.34m, item.Amount);
        Assert.Equal("GBP", item.Currency);
        Assert.Equal(_merchantId, item.MerchantId);
        Assert.Equal("TERM-0001", item.TerminalId);
        Assert.Equal("999999******7893", item.MaskedPan);
        Assert.Equal("ORDER-1", item.MerchantReference);
        Assert.Equal("00", item.AcquirerResponseCode);
        Assert.Equal(T0, item.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, item.CreatedAtUtc.Kind);
        Assert.Equal(T0.AddSeconds(1), item.CompletedAtUtc);

        var pending = page.Items[0];
        Assert.Null(pending.AcquirerResponseCode);
        Assert.Null(pending.CompletedAtUtc);
        Assert.Null(pending.MerchantReference);
    }

    [Fact]
    public async Task NoMatches_ReturnsEmptyPage()
    {
        var page = await ListAsync(new TransactionListCriteria());

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task Limit_CapsTheNumberOfRows()
    {
        for (var i = 0; i < 3; i++)
        {
            await SeedAsync(T0.AddMinutes(i));
        }

        Assert.Equal(2, (await ListAsync(new TransactionListCriteria(), limit: 2)).Items.Count);
    }

    [Fact]
    public async Task CursorPaging_ReadsEveryRowOnce_InOrder()
    {
        var seeded = new List<Transaction>();
        for (var i = 0; i < 5; i++)
        {
            seeded.Add(await SeedAsync(T0.AddMinutes(i)));
        }

        var newestFirst = seeded.AsEnumerable().Reverse().Select(t => t.Id);

        Assert.Equal(newestFirst, await ReadAllPagesAsync(pageSize: 2));
    }

    [Fact]
    public async Task CursorPaging_IsNotShiftedByNewerTransactions()
    {
        var older = await SeedAsync(T0);
        var middle = await SeedAsync(T0.AddMinutes(1));
        var newest = await SeedAsync(T0.AddMinutes(2));

        var firstPage = (await ListAsync(new TransactionListCriteria(), limit: 2)).Items;
        Assert.Equal([newest.Id, middle.Id], firstPage.Select(r => r.Id));

        // A transaction created between page requests must not reappear or push rows onto the next page.
        await SeedAsync(T0.AddMinutes(10));

        var after = TransactionListCursor.After(firstPage[^1], TransactionSortField.CreatedAt, SortDirection.Descending);
        var secondPage = await ListAsync(new TransactionListCriteria { After = after }, limit: 2);

        Assert.Equal([older.Id], secondPage.Items.Select(r => r.Id));
    }

    [Fact]
    public async Task StatusFilter_MatchesAnyOfTheGivenStatuses()
    {
        await SeedAsync(T0, status: TransactionStatus.Approved);
        var declined = await SeedAsync(T0.AddMinutes(1), status: TransactionStatus.Declined);
        var failed = await SeedAsync(T0.AddMinutes(2), status: TransactionStatus.Failed);
        await SeedAsync(T0.AddMinutes(3), status: TransactionStatus.Pending);

        var page = await ListAsync(new TransactionListCriteria
        {
            Statuses = [TransactionStatus.Declined, TransactionStatus.Failed]
        });

        Assert.Equal([failed.Id, declined.Id], page.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task ProcessingOutcomeFilter_MatchesExactly()
    {
        await SeedAsync(T0, status: TransactionStatus.Approved);
        var timedOut = await SeedAsync(T0.AddMinutes(1), status: TransactionStatus.TimedOut);

        var page = await ListAsync(new TransactionListCriteria { ProcessingOutcome = ProcessingOutcome.Timeout });

        Assert.Equal(timedOut.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task TypeFilter_MatchesPurchases()
    {
        var purchase = await SeedAsync(T0);

        var page = await ListAsync(new TransactionListCriteria { Type = TransactionType.Purchase });

        Assert.Equal(purchase.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task TerminalCurrencyAndReferenceFilters_MatchExactly()
    {
        var match = await SeedAsync(T0, currency: "USD", terminalId: "TERM-A", merchantReference: "REF-1");
        await SeedAsync(T0.AddMinutes(1), currency: "EUR", terminalId: "TERM-A", merchantReference: "REF-1");
        await SeedAsync(T0.AddMinutes(2), currency: "USD", terminalId: "TERM-B", merchantReference: "REF-1");
        await SeedAsync(T0.AddMinutes(3), currency: "USD", terminalId: "TERM-A", merchantReference: "REF-2");

        var page = await ListAsync(new TransactionListCriteria
        {
            TerminalId = "TERM-A",
            Currency = Currency.Create("USD"),
            MerchantReference = "REF-1"
        });

        Assert.Equal(match.Id, Assert.Single(page.Items).Id);
    }

    [Fact]
    public async Task MerchantFilter_ExcludesOtherMerchants()
    {
        await SeedAsync(T0);

        var page = await ListAsync(new TransactionListCriteria { MerchantId = Guid.NewGuid().ToString() });

        Assert.Empty(page.Items);
    }

    [Fact]
    public async Task CreatedRange_FromIsInclusive_ToIsExclusive()
    {
        await SeedAsync(T0.AddMinutes(-1));
        var atFrom = await SeedAsync(T0);
        var inside = await SeedAsync(T0.AddMinutes(30));
        await SeedAsync(T0.AddHours(1));

        var page = await ListAsync(new TransactionListCriteria
        {
            CreatedFromUtc = T0,
            CreatedToUtc = T0.AddHours(1)
        });

        Assert.Equal([inside.Id, atFrom.Id], page.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task AmountRange_IsInclusiveOnBothEnds()
    {
        await SeedAsync(T0, 9.99m);
        var atMin = await SeedAsync(T0.AddMinutes(1), 10.00m);
        var atMax = await SeedAsync(T0.AddMinutes(2), 20.00m);
        await SeedAsync(T0.AddMinutes(3), 20.01m);

        var page = await ListAsync(new TransactionListCriteria { MinAmount = 10m, MaxAmount = 20m });

        Assert.Equal([atMax.Id, atMin.Id], page.Items.Select(i => i.Id));
    }

    [Theory]
    [InlineData(TransactionSortField.Amount, SortDirection.Ascending)]
    [InlineData(TransactionSortField.Amount, SortDirection.Descending)]
    [InlineData(TransactionSortField.CreatedAt, SortDirection.Ascending)]
    [InlineData(TransactionSortField.CreatedAt, SortDirection.Descending)]
    public async Task SortingWithCursors_OrdersByField_WithIdTieBreaker(TransactionSortField sortBy, SortDirection direction)
    {
        // Two pairs with equal sort values, so the ID tie-breaker decides within each pair.
        var seeded = new[]
        {
            await SeedAsync(T0, 30m),
            await SeedAsync(T0, 10m),
            await SeedAsync(T0.AddMinutes(1), 20m),
            await SeedAsync(T0.AddMinutes(1), 20m)
        };

        Func<Transaction, IComparable> key = sortBy == TransactionSortField.Amount
            ? t => t.Amount.Amount
            : t => t.CreatedAtUtc;
        // PostgreSQL orders uuid values bytewise, which matches the ordinal order of their hex strings.
        var expected = direction == SortDirection.Ascending
            ? seeded.OrderBy(key).ThenBy(t => t.Id.ToString(), StringComparer.Ordinal)
            : seeded.OrderByDescending(key).ThenByDescending(t => t.Id.ToString(), StringComparer.Ordinal);

        // Pages of one: every cursor lands between rows with equal sort values at least once,
        // which proves the (sort value, id) keyset neither skips nor repeats ties.
        Assert.Equal(expected.Select(t => t.Id), await ReadAllPagesAsync(pageSize: 1, sortBy, direction));

        // One page with everything must give the same order.
        var single = await ListAsync(new TransactionListCriteria { SortBy = sortBy, SortDirection = direction });
        Assert.Equal(expected.Select(t => t.Id), single.Items.Select(i => i.Id));
    }

    [Fact]
    public async Task ListQuery_DoesNotReadEventsTable()
    {
        await SeedAsync(T0);
        var sql = new List<string>();

        var options = new DbContextOptionsBuilder<PayFlowLabDbContext>()
            .UseNpgsql(await PostgresDatabase.GetConnectionStringAsync())
            .LogTo(sql.Add, [DbLoggerCategory.Database.Command.Name])
            .Options;

        await using (var context = new PayFlowLabDbContext(options))
        {
            // With a cursor, so the keyset predicate is part of the checked SQL too.
            var after = new TransactionListCursor(
                TransactionSortField.CreatedAt, SortDirection.Descending, T0.AddDays(1), 1m, Guid.NewGuid());
            var rows = await new EfTransactionRepository(context).ListAsync(
                new TransactionListCriteria { MerchantId = _merchantId, After = after }, 10, CancellationToken.None);
            Assert.Single(rows);
        }

        Assert.NotEmpty(sql);
        Assert.All(sql, s => Assert.DoesNotContain("transaction_events", s));
    }
}

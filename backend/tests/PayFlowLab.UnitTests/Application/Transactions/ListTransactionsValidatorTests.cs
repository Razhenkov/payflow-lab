using PayFlowLab.Application.Transactions.ListTransactions;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class ListTransactionsValidatorTests
{
    private readonly ListTransactionsValidator _validator = new();

    private TransactionListCriteria ValidCriteria(ListTransactionsQuery query)
    {
        var result = _validator.Validate(query);
        Assert.True(result.IsSuccess, result.Error?.FieldErrors is { } errors
            ? string.Join("; ", errors.Select(e => $"{e.Key}: {string.Join(", ", e.Value)}"))
            : null);
        return result.Value!;
    }

    private string[] ErrorFields(ListTransactionsQuery query)
    {
        var result = _validator.Validate(query);
        Assert.False(result.IsSuccess);
        return result.Error.FieldErrors!.Keys.Order(StringComparer.Ordinal).ToArray();
    }

    [Fact]
    public void EmptyQuery_UsesDefaults()
    {
        var criteria = ValidCriteria(new ListTransactionsQuery());

        Assert.Null(criteria.After);
        Assert.Equal(20, criteria.PageSize);
        Assert.Equal(TransactionSortField.CreatedAt, criteria.SortBy);
        Assert.Equal(SortDirection.Descending, criteria.SortDirection);
        Assert.Null(criteria.MerchantId);
        Assert.Null(criteria.TerminalId);
        Assert.Empty(criteria.Statuses);
        Assert.Null(criteria.Type);
        Assert.Null(criteria.ProcessingOutcome);
        Assert.Null(criteria.Currency);
        Assert.Null(criteria.MerchantReference);
        Assert.Null(criteria.CreatedFromUtc);
        Assert.Null(criteria.CreatedToUtc);
        Assert.Null(criteria.MinAmount);
        Assert.Null(criteria.MaxAmount);
    }

    [Fact]
    public void BlankValues_AreTreatedAsNotGiven()
    {
        var criteria = ValidCriteria(new ListTransactionsQuery
        {
            Cursor = "",
            PageSize = " ",
            MerchantId = "",
            Status = ["", " "],
            Currency = "",
            CreatedFrom = "",
            MinAmount = "",
            SortBy = "",
            SortDirection = ""
        });

        Assert.Null(criteria.After);
        Assert.Null(criteria.MerchantId);
        Assert.Empty(criteria.Statuses);
        Assert.Null(criteria.Currency);
    }

    [Fact]
    public void AllValidValues_AreParsed()
    {
        var criteria = ValidCriteria(new ListTransactionsQuery
        {
            PageSize = "50",
            MerchantId = "5421e1f7-6f5c-4a78-837d-16a073f15f89",
            TerminalId = "TERM_0001",
            Status = ["Approved", "declined"],
            Type = "purchase",
            ProcessingOutcome = "COMPLETED",
            Currency = "eur",
            MerchantReference = "ORDER-1",
            CreatedFrom = "2026-12-01T00:00:00Z",
            CreatedTo = "2026-12-18T12:30:00.5+02:00",
            MinAmount = "10",
            MaxAmount = "99.99",
            SortBy = "Amount",
            SortDirection = "ASC"
        });

        Assert.Equal(50, criteria.PageSize);
        Assert.Equal("5421e1f7-6f5c-4a78-837d-16a073f15f89", criteria.MerchantId);
        Assert.Equal("TERM_0001", criteria.TerminalId);
        Assert.Equal([TransactionStatus.Approved, TransactionStatus.Declined], criteria.Statuses);
        Assert.Equal(TransactionType.Purchase, criteria.Type);
        Assert.Equal(ProcessingOutcome.Completed, criteria.ProcessingOutcome);
        Assert.Equal("EUR", criteria.Currency?.Code);
        Assert.Equal("ORDER-1", criteria.MerchantReference);
        Assert.Equal(new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc), criteria.CreatedFromUtc);
        Assert.Equal(new DateTime(2026, 12, 18, 10, 30, 0, 500, DateTimeKind.Utc), criteria.CreatedToUtc);
        Assert.Equal(DateTimeKind.Utc, criteria.CreatedToUtc!.Value.Kind);
        Assert.Equal(10m, criteria.MinAmount);
        Assert.Equal(99.99m, criteria.MaxAmount);
        Assert.Equal(TransactionSortField.Amount, criteria.SortBy);
        Assert.Equal(SortDirection.Ascending, criteria.SortDirection);
    }

    [Fact]
    public void RepeatedStatus_IsDeduplicated()
    {
        var criteria = ValidCriteria(new ListTransactionsQuery { Status = ["Failed", "failed", "TimedOut"] });

        Assert.Equal([TransactionStatus.Failed, TransactionStatus.TimedOut], criteria.Statuses);
    }

    [Theory]
    [InlineData("1", 1)]
    [InlineData("100", 100)]
    public void PageSize_AtLimits_IsAccepted(string value, int expected)
    {
        Assert.Equal(expected, ValidCriteria(new ListTransactionsQuery { PageSize = value }).PageSize);
    }

    public static TheoryData<ListTransactionsQuery, string> InvalidQueries() => new()
    {
        { new ListTransactionsQuery { PageSize = "abc" }, "pageSize" },
        { new ListTransactionsQuery { PageSize = "0" }, "pageSize" },
        { new ListTransactionsQuery { PageSize = "101" }, "pageSize" },
        { new ListTransactionsQuery { MerchantId = "MERCH 001" }, "merchantId" },
        { new ListTransactionsQuery { MerchantId = new string('M', 37) }, "merchantId" },
        { new ListTransactionsQuery { TerminalId = "TERM/1" }, "terminalId" },
        { new ListTransactionsQuery { Status = ["Approved", "Unknown"] }, "status" },
        { new ListTransactionsQuery { Status = ["2"] }, "status" },
        { new ListTransactionsQuery { Type = "Refund" }, "type" },
        { new ListTransactionsQuery { Type = "1" }, "type" },
        { new ListTransactionsQuery { ProcessingOutcome = "Done" }, "processingOutcome" },
        { new ListTransactionsQuery { Currency = "JPY" }, "currency" },
        { new ListTransactionsQuery { MerchantReference = new string('R', 65) }, "merchantReference" },
        { new ListTransactionsQuery { CreatedFrom = "2026-12-18T10:00:00" }, "createdFrom" },
        { new ListTransactionsQuery { CreatedFrom = "2026-12-18" }, "createdFrom" },
        { new ListTransactionsQuery { CreatedFrom = "yesterday" }, "createdFrom" },
        { new ListTransactionsQuery { CreatedTo = "2026-12-18T10:00:00 02:00" }, "createdTo" },
        { new ListTransactionsQuery { MinAmount = "0" }, "minAmount" },
        { new ListTransactionsQuery { MinAmount = "-5" }, "minAmount" },
        { new ListTransactionsQuery { MinAmount = "1.234" }, "minAmount" },
        { new ListTransactionsQuery { MaxAmount = "ten" }, "maxAmount" },
        { new ListTransactionsQuery { SortBy = "status" }, "sortBy" },
        { new ListTransactionsQuery { SortDirection = "up" }, "sortDirection" },
    };

    [Theory]
    [MemberData(nameof(InvalidQueries))]
    public void InvalidParameter_ReportsOnlyThatField(ListTransactionsQuery query, string field)
    {
        Assert.Equal([field], ErrorFields(query));
    }

    [Theory]
    [InlineData("2026-12-18T10:00:00Z", "2026-12-18T10:00:00Z")]
    [InlineData("2026-12-18T10:00:00Z", "2026-12-18T09:00:00Z")]
    [InlineData("2026-12-18T10:00:00Z", "2026-12-18T11:00:00+02:00")]
    public void CreatedTo_NotAfterCreatedFrom_ReportsCreatedTo(string from, string to)
    {
        Assert.Equal(["createdTo"], ErrorFields(new ListTransactionsQuery { CreatedFrom = from, CreatedTo = to }));
    }

    [Fact]
    public void MaxAmount_BelowMinAmount_ReportsMaxAmount()
    {
        Assert.Equal(["maxAmount"], ErrorFields(new ListTransactionsQuery { MinAmount = "50", MaxAmount = "49.99" }));
    }

    [Fact]
    public void MaxAmount_EqualToMinAmount_IsAccepted()
    {
        var criteria = ValidCriteria(new ListTransactionsQuery { MinAmount = "50", MaxAmount = "50.00" });

        Assert.Equal(50m, criteria.MinAmount);
        Assert.Equal(50m, criteria.MaxAmount);
    }

    [Fact]
    public void SeveralInvalidParameters_ReportsEach()
    {
        var fields = ErrorFields(new ListTransactionsQuery { PageSize = "0", Currency = "XXX", SortBy = "id" });

        Assert.Equal(["currency", "pageSize", "sortBy"], fields);
    }

    private static readonly TransactionListCursor AmountAscCursor = new(
        TransactionSortField.Amount, SortDirection.Ascending, TestData.Now, 25.50m, Guid.NewGuid());

    [Fact]
    public void Cursor_ForSameSort_IsDecodedIntoCriteria()
    {
        var criteria = ValidCriteria(new ListTransactionsQuery
        {
            Cursor = AmountAscCursor.Encode(),
            SortBy = "amount",
            SortDirection = "asc"
        });

        Assert.Equal(AmountAscCursor, criteria.After);
    }

    [Theory]
    [InlineData(null, null)]
    [InlineData("amount", "desc")]
    [InlineData("createdAt", "asc")]
    public void Cursor_ForDifferentSort_ReportsCursor(string? sortBy, string? sortDirection)
    {
        var fields = ErrorFields(new ListTransactionsQuery
        {
            Cursor = AmountAscCursor.Encode(),
            SortBy = sortBy,
            SortDirection = sortDirection
        });

        Assert.Equal(["cursor"], fields);
    }

    [Theory]
    [InlineData("not-a-cursor")]
    [InlineData("eyJ2IjoxfQ")] // {"v":1}: missing fields
    [InlineData("%%%")]
    public void Cursor_Malformed_ReportsCursor(string cursor)
    {
        Assert.Equal(["cursor"], ErrorFields(new ListTransactionsQuery { Cursor = cursor }));
    }
}

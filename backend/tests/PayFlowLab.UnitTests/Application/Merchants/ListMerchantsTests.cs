using PayFlowLab.Application.Common;
using PayFlowLab.Application.Merchants.ListMerchants;
using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Merchants;
using PayFlowLab.UnitTests.TestDoubles;

namespace PayFlowLab.UnitTests.Application.Merchants;

public class ListMerchantsTests
{
    private readonly ListMerchantsValidator _validator = new();

    [Fact]
    public void Validator_Defaults()
    {
        var criteria = _validator.Validate(new ListMerchantsQuery()).Value!;

        Assert.Equal(MerchantListCriteria.DefaultPageSize, criteria.PageSize);
        Assert.Null(criteria.After);
        Assert.Null(criteria.Status);
        Assert.Null(criteria.NameContains);
        Assert.Null(criteria.MerchantId);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("101")]
    [InlineData("abc")]
    [InlineData("-1")]
    public void Validator_RejectsInvalidPageSize(string pageSize)
    {
        var result = _validator.Validate(new ListMerchantsQuery { PageSize = pageSize });

        Assert.Contains("pageSize", result.Error!.FieldErrors!.Keys);
    }

    [Theory]
    [InlineData("suspended", MerchantStatus.Suspended)]
    [InlineData("Active", MerchantStatus.Active)]
    public void Validator_ParsesStatusNamesCaseInsensitively(string value, MerchantStatus expected)
    {
        Assert.Equal(expected, _validator.Validate(new ListMerchantsQuery { Status = value }).Value!.Status);
    }

    [Theory]
    [InlineData("1")]
    [InlineData("Closed")]
    public void Validator_RejectsUnknownStatus(string value)
    {
        var result = _validator.Validate(new ListMerchantsQuery { Status = value });

        Assert.Contains("status", result.Error!.FieldErrors!.Keys);
    }

    [Fact]
    public void Validator_SearchIsANameOrAnExactId()
    {
        var id = Guid.NewGuid();

        var byName = _validator.Validate(new ListMerchantsQuery { Search = "  coffee " }).Value!;
        var byId = _validator.Validate(new ListMerchantsQuery { Search = id.ToString() }).Value!;

        Assert.Equal("coffee", byName.NameContains);
        Assert.Null(byName.MerchantId);
        Assert.Equal(id, byId.MerchantId);
        Assert.Null(byId.NameContains);
    }

    [Fact]
    public void Validator_RejectsTooLongSearch()
    {
        var result = _validator.Validate(new ListMerchantsQuery { Search = new string('a', 101) });

        Assert.Contains("search", result.Error!.FieldErrors!.Keys);
    }

    [Theory]
    [InlineData("not-a-cursor!")]
    [InlineData("eyJ2Ijo5OX0")] // {"v":99}
    public void Validator_RejectsInvalidCursor(string cursor)
    {
        var result = _validator.Validate(new ListMerchantsQuery { Cursor = cursor });

        Assert.Contains("cursor", result.Error!.FieldErrors!.Keys);
    }

    [Fact]
    public void Cursor_RoundTrips()
    {
        var cursor = new MerchantListCursor(TestData.Now, Guid.NewGuid());

        Assert.True(MerchantListCursor.TryDecode(cursor.Encode(), out var decoded));
        Assert.Equal(cursor, decoded);
    }

    [Fact]
    public async Task Handler_PagesThroughAllMerchantsNewestFirst()
    {
        var repository = new InMemoryMerchantRepository();
        for (var i = 0; i < 5; i++)
        {
            await repository.AddAsync(
                Merchant.Create($"Shop {i}", "BG", Currency.Create("EUR"), null, TestData.Now.AddMinutes(i)),
                CancellationToken.None);
        }

        var handler = new ListMerchantsHandler(_validator, repository);
        var names = new List<string>();
        string? cursor = null;
        var pages = 0;

        do
        {
            var page = (await handler.HandleAsync(
                new ListMerchantsQuery { PageSize = "2", Cursor = cursor }, CancellationToken.None)).Value!;
            names.AddRange(page.Items.Select(m => m.Name));
            cursor = page.NextCursor;
            pages++;
        }
        while (cursor is not null);

        Assert.Equal(3, pages);
        Assert.Equal(["Shop 4", "Shop 3", "Shop 2", "Shop 1", "Shop 0"], names);
    }

    [Fact]
    public async Task Handler_ReturnsValidationErrors()
    {
        var result = await new ListMerchantsHandler(_validator, new InMemoryMerchantRepository())
            .HandleAsync(new ListMerchantsQuery { PageSize = "0" }, CancellationToken.None);

        Assert.Equal(ErrorType.Validation, result.Error!.Type);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PayFlowLab.IntegrationTests.Endpoints;

public class ListTransactionsEndpointTests : IClassFixture<CustomWebApplicationFactory>, IAsyncLifetime
{
    // Fictional, Luhn-valid, simulator BIN 999999 (see appsettings.json).
    private const string SimulatorPan = "9999991234567893";

    private readonly HttpClient _client;

    // Shared database: each test creates its own merchant and filters by it.
    private string _merchantId = string.Empty;

    public ListTransactionsEndpointTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    public async Task InitializeAsync() =>
        _merchantId = (await MerchantEndpointsTests.CreateMerchantAsync(_client)).ToString();

    public Task DisposeAsync() => Task.CompletedTask;

    private async Task<Guid> CreatePurchaseAsync(decimal amount, string currency = "EUR")
    {
        var response = await TransactionEndpointsTests.PostPurchaseAsync(_client, new
        {
            merchantId = _merchantId,
            terminalId = "TERM-0001",
            amount,
            currency,
            cardNumber = SimulatorPan,
            merchantReference = "ORDER-LIST"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
    }

    [Fact]
    public async Task List_ByMerchant_ReturnsCreatedPurchasesNewestFirst()
    {
        var first = await CreatePurchaseAsync(10m);
        var second = await CreatePurchaseAsync(20m, "USD");

        var response = await _client.GetAsync($"/api/transactions?merchantId={_merchantId}");
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain(SimulatorPan, raw);

        var body = JsonDocument.Parse(raw).RootElement;
        Assert.Equal(20, body.GetProperty("pageSize").GetInt32());
        Assert.False(body.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("nextCursor").ValueKind);

        var items = body.GetProperty("items").EnumerateArray().ToArray();
        Assert.Equal([second, first], items.Select(i => i.GetProperty("id").GetGuid()));

        var item = items[0];
        Assert.Equal("Purchase", item.GetProperty("type").GetString());
        Assert.Equal("Approved", item.GetProperty("status").GetString());
        Assert.Equal("Completed", item.GetProperty("processingOutcome").GetString());
        Assert.Equal(20m, item.GetProperty("amount").GetDecimal());
        Assert.Equal("USD", item.GetProperty("currency").GetString());
        Assert.Equal(_merchantId, item.GetProperty("merchantId").GetString());
        Assert.Equal("999999******7893", item.GetProperty("maskedPan").GetString());
        Assert.Equal("ORDER-LIST", item.GetProperty("merchantReference").GetString());
        Assert.Equal("00", item.GetProperty("acquirerResponseCode").GetString());
        Assert.True(item.GetProperty("simulated").GetBoolean());
        Assert.False(item.TryGetProperty("events", out _));
    }

    [Fact]
    public async Task List_FollowingNextCursor_WithFiltersAndSorting_ReadsEachMatchOnce()
    {
        var small = await CreatePurchaseAsync(5m);
        var medium = await CreatePurchaseAsync(30m);
        var large = await CreatePurchaseAsync(50m);
        await CreatePurchaseAsync(70m, "GBP");

        var baseUrl = $"/api/transactions?merchantId={_merchantId}&currency=eur&status=Approved&status=Declined" +
                      "&minAmount=1&maxAmount=60&sortBy=amount&sortDirection=asc&pageSize=2";

        var first = await _client.GetFromJsonAsync<JsonElement>(baseUrl);
        Assert.True(first.GetProperty("hasMore").GetBoolean());
        var cursor = first.GetProperty("nextCursor").GetString();
        Assert.False(string.IsNullOrEmpty(cursor));

        var second = await _client.GetFromJsonAsync<JsonElement>($"{baseUrl}&cursor={Uri.EscapeDataString(cursor!)}");
        Assert.False(second.GetProperty("hasMore").GetBoolean());
        Assert.Equal(JsonValueKind.Null, second.GetProperty("nextCursor").ValueKind);

        var ids = first.GetProperty("items").EnumerateArray()
            .Concat(second.GetProperty("items").EnumerateArray())
            .Select(i => i.GetProperty("id").GetGuid());
        Assert.Equal([small, medium, large], ids);
    }

    [Fact]
    public async Task List_CursorWithDifferentSort_Returns400()
    {
        await CreatePurchaseAsync(10m);
        await CreatePurchaseAsync(20m);

        var first = await _client.GetFromJsonAsync<JsonElement>(
            $"/api/transactions?merchantId={_merchantId}&pageSize=1");
        var cursor = Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!);

        var response = await _client.GetAsync(
            $"/api/transactions?merchantId={_merchantId}&pageSize=1&sortBy=amount&cursor={cursor}");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal(["cursor"], errors.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public async Task List_CreatedRangeWithEncodedOffset_IsAccepted()
    {
        var id = await CreatePurchaseAsync(10m);
        var from = Uri.EscapeDataString(DateTimeOffset.UtcNow.AddHours(-1).ToOffset(TimeSpan.FromHours(2)).ToString("yyyy-MM-dd'T'HH:mm:sszzz"));

        var response = await _client.GetAsync($"/api/transactions?merchantId={_merchantId}&createdFrom={from}");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(id, Assert.Single(body.GetProperty("items").EnumerateArray()).GetProperty("id").GetGuid());
    }

    [Fact]
    public async Task List_InvalidParameters_Returns400WithFieldErrors()
    {
        var response = await _client.GetAsync(
            "/api/transactions?cursor=bogus&pageSize=500&status=Unknown&currency=JPY&createdFrom=2026-12-18T10:00:00&sortBy=id");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.Equal(
            ["createdFrom", "currency", "cursor", "pageSize", "sortBy", "status"],
            errors.EnumerateObject().Select(p => p.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task OpenApi_DocumentsListEndpointAndParameters()
    {
        var document = await _client.GetFromJsonAsync<JsonElement>("/openapi/v1.json");

        var operation = document.GetProperty("paths").GetProperty("/api/transactions").GetProperty("get");
        var names = operation.GetProperty("parameters").EnumerateArray()
            .Select(p => p.GetProperty("name").GetString()!)
            .ToArray();

        Assert.Equal("ListTransactions", operation.GetProperty("operationId").GetString());
        Assert.Equal(
            [
                "pageSize", "cursor", "merchantId", "terminalId", "status", "type", "processingOutcome", "currency",
                "merchantReference", "createdFrom", "createdTo", "minAmount", "maxAmount", "sortBy", "sortDirection"
            ],
            names);
        Assert.True(operation.GetProperty("responses").TryGetProperty("200", out _));
        Assert.True(operation.GetProperty("responses").TryGetProperty("400", out _));
    }
}

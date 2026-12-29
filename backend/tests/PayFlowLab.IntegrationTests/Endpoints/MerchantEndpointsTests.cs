using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using PayFlowLab.Infrastructure.Merchants;
using PayFlowLab.Infrastructure.Persistence;
using PayFlowLab.IntegrationTests.Infrastructure;

namespace PayFlowLab.IntegrationTests.Endpoints;

public class MerchantEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;
    private readonly HttpClient _client;

    public MerchantEndpointsTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    /// <summary>Creates an active merchant through the API and returns its ID.</summary>
    internal static async Task<Guid> CreateMerchantAsync(HttpClient client, string? name = null)
    {
        var response = await client.PostAsJsonAsync("/api/merchants", new
        {
            name = name ?? $"Test Merchant {Guid.NewGuid():N}",
            countryCode = "BG",
            defaultCurrency = "EUR",
            merchantCategoryCode = "5999"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("merchantId").GetGuid();
    }

    private async Task<JsonElement> GetJsonAsync(string url)
    {
        var response = await _client.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    [Fact]
    public async Task Create_Returns201WithGeneratedIdAndLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/merchants", new
        {
            name = "  Simulated Florist ",
            countryCode = "de",
            defaultCurrency = "usd"
        });

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        var id = json.GetProperty("merchantId").GetGuid();

        Assert.Equal($"/api/merchants/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Simulated Florist", json.GetProperty("name").GetString());
        Assert.Equal("DE", json.GetProperty("countryCode").GetString());
        Assert.Equal("USD", json.GetProperty("defaultCurrency").GetString());
        Assert.Equal(JsonValueKind.Null, json.GetProperty("merchantCategoryCode").ValueKind);
        Assert.Equal("Active", json.GetProperty("status").GetString());

        var fetched = await GetJsonAsync($"/api/merchants/{id}");
        Assert.Equal("Simulated Florist", fetched.GetProperty("name").GetString());
    }

    [Fact]
    public async Task Create_InvalidInput_Returns400WithFieldErrors()
    {
        var response = await _client.PostAsJsonAsync("/api/merchants", new
        {
            name = "",
            countryCode = "BGR",
            defaultCurrency = "JPY",
            merchantCategoryCode = "12"
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        foreach (var field in new[] { "name", "countryCode", "defaultCurrency", "merchantCategoryCode" })
        {
            Assert.True(errors.TryGetProperty(field, out _), $"Expected an error for {field}.");
        }
    }

    [Theory]
    [InlineData("/api/merchants/00000000-0000-0000-0000-000000000001")]
    [InlineData("/api/merchants/not-a-guid")]
    public async Task Get_Unknown_Returns404(string url)
    {
        Assert.Equal(HttpStatusCode.NotFound, (await _client.GetAsync(url)).StatusCode);
    }

    [Fact]
    public async Task Update_ReplacesDetails()
    {
        var id = await CreateMerchantAsync(_client);

        var response = await _client.PutAsJsonAsync($"/api/merchants/{id}", new
        {
            name = "Renamed Merchant",
            countryCode = "FR",
            defaultCurrency = "GBP",
            merchantCategoryCode = "5411"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Renamed Merchant", json.GetProperty("name").GetString());
        Assert.Equal("FR", json.GetProperty("countryCode").GetString());
        Assert.Equal("GBP", json.GetProperty("defaultCurrency").GetString());
        Assert.Equal("5411", json.GetProperty("merchantCategoryCode").GetString());
    }

    [Fact]
    public async Task Update_UnknownMerchant_Returns404()
    {
        var response = await _client.PutAsJsonAsync($"/api/merchants/{Guid.NewGuid()}", new
        {
            name = "X",
            countryCode = "BG",
            defaultCurrency = "EUR"
        });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SuspendAndActivate_AreIdempotent()
    {
        var id = await CreateMerchantAsync(_client);

        for (var i = 0; i < 2; i++)
        {
            var suspended = await _client.PostAsync($"/api/merchants/{id}/suspend", null);
            Assert.Equal(HttpStatusCode.OK, suspended.StatusCode);
            Assert.Equal("Suspended",
                (await suspended.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());
        }

        var active = await _client.PostAsync($"/api/merchants/{id}/activate", null);
        Assert.Equal("Active", (await active.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("status").GetString());

        Assert.Equal(HttpStatusCode.NotFound,
            (await _client.PostAsync($"/api/merchants/{Guid.NewGuid()}/suspend", null)).StatusCode);
    }

    [Fact]
    public async Task List_SearchStatusFilterAndCursorPaging()
    {
        // Shared database: a unique name tag isolates this test's merchants.
        var tag = Guid.NewGuid().ToString("N")[..12];
        var ids = new List<Guid>();
        for (var i = 0; i < 3; i++)
        {
            ids.Add(await CreateMerchantAsync(_client, $"List {tag} {i}"));
        }

        await _client.PostAsync($"/api/merchants/{ids[0]}/suspend", null);

        // Search is case-insensitive; pages of 2, newest first.
        var first = await GetJsonAsync($"/api/merchants?search={tag.ToUpperInvariant()}&pageSize=2");
        Assert.Equal(2, first.GetProperty("items").GetArrayLength());
        Assert.True(first.GetProperty("hasMore").GetBoolean());

        var cursor = Uri.EscapeDataString(first.GetProperty("nextCursor").GetString()!);
        var second = await GetJsonAsync($"/api/merchants?search={tag}&pageSize=2&cursor={cursor}");
        Assert.Equal(1, second.GetProperty("items").GetArrayLength());
        Assert.False(second.GetProperty("hasMore").GetBoolean());

        var listed = first.GetProperty("items").EnumerateArray()
            .Concat(second.GetProperty("items").EnumerateArray())
            .Select(m => m.GetProperty("merchantId").GetGuid())
            .ToArray();
        Assert.Equal(ids.AsEnumerable().Reverse(), listed);

        var suspended = await GetJsonAsync($"/api/merchants?search={tag}&status=Suspended");
        Assert.Equal(ids[0], Assert.Single(suspended.GetProperty("items").EnumerateArray()).GetProperty("merchantId").GetGuid());

        var byId = await GetJsonAsync($"/api/merchants?search={ids[1]}");
        Assert.Equal(ids[1], Assert.Single(byId.GetProperty("items").EnumerateArray()).GetProperty("merchantId").GetGuid());
    }

    [Fact]
    public async Task List_SearchTreatsWildcardsLiterally()
    {
        var tag = Guid.NewGuid().ToString("N")[..12];
        await CreateMerchantAsync(_client, $"Wild {tag} 100%_off");
        await CreateMerchantAsync(_client, $"Wild {tag} plain");

        var result = await GetJsonAsync($"/api/merchants?search={Uri.EscapeDataString($"{tag} 100%_")}");

        Assert.Single(result.GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task List_InvalidParameters_Return400()
    {
        var response = await _client.GetAsync("/api/merchants?pageSize=0&status=Closed&cursor=bad!");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var errors = (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("errors");
        Assert.True(errors.TryGetProperty("pageSize", out _));
        Assert.True(errors.TryGetProperty("status", out _));
        Assert.True(errors.TryGetProperty("cursor", out _));
    }

    [Fact]
    public async Task Purchase_ForUnknownMerchant_Returns422OnMerchantId()
    {
        var response = await TransactionEndpointsTests.PostPurchaseAsync(_client, PurchaseFor(Guid.NewGuid().ToString()));

        await AssertMerchantProblemAsync(response, "does not exist");
    }

    [Fact]
    public async Task Purchase_ForNonGuidMerchant_Returns422()
    {
        var response = await TransactionEndpointsTests.PostPurchaseAsync(_client, PurchaseFor("MERCH-001"));

        await AssertMerchantProblemAsync(response, "does not exist");
    }

    [Fact]
    public async Task Purchase_ForSuspendedMerchant_Returns422_ButReplaysStillReturnTheOriginal()
    {
        var id = await CreateMerchantAsync(_client);
        var key = Guid.NewGuid().ToString();
        var body = PurchaseFor(id.ToString());

        var created = await TransactionEndpointsTests.PostPurchaseAsync(_client, body, key);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        var transactionId = (await created.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();

        await _client.PostAsync($"/api/merchants/{id}/suspend", null);

        var replay = await TransactionEndpointsTests.PostPurchaseAsync(_client, body, key);
        Assert.Equal(HttpStatusCode.OK, replay.StatusCode);
        Assert.Equal(transactionId, (await replay.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid());

        var newPurchase = await TransactionEndpointsTests.PostPurchaseAsync(_client, body);
        await AssertMerchantProblemAsync(newPurchase, "is suspended");

        await _client.PostAsync($"/api/merchants/{id}/activate", null);
        Assert.Equal(HttpStatusCode.Created,
            (await TransactionEndpointsTests.PostPurchaseAsync(_client, body)).StatusCode);
    }

    [Fact]
    public async Task Merchants_AreStoredInTheirOwnSchema()
    {
        await using var context = await PostgresDatabase.CreateDbContextAsync();

        var schemas = await context.Database
            .SqlQueryRaw<string>("SELECT table_schema AS \"Value\" FROM information_schema.tables WHERE table_name = 'merchants'")
            .ToListAsync();

        Assert.Equal(["merchants"], schemas);
    }

    [Fact]
    public async Task DevelopmentSeed_ExistsAndIsIdempotent()
    {
        // The host runs in Development, so startup has already seeded; running it again adds nothing.
        await _factory.Services.SeedDevelopmentMerchantsAsync();

        using var scope = _factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<PayFlowLabDbContext>();
        var seeded = await context.Merchants
            .Where(m => m.Id == DevelopmentMerchantSeeder.CoffeeShopId || m.Id == DevelopmentMerchantSeeder.BookstoreId)
            .CountAsync();

        Assert.Equal(2, seeded);
    }

    private static object PurchaseFor(string merchantId) => new
    {
        merchantId,
        terminalId = "TERM-0001",
        amount = 10.00m,
        currency = "EUR",
        cardNumber = "9999991234567893",
        merchantReference = "ORDER-MERCHANT"
    };

    private static async Task AssertMerchantProblemAsync(HttpResponseMessage response, string expectedText)
    {
        Assert.Equal(HttpStatusCode.UnprocessableEntity, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        var message = Assert.Single(problem.GetProperty("errors").GetProperty("merchantId").EnumerateArray()).GetString();
        Assert.Contains(expectedText, message);
    }
}

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace PayFlowLab.IntegrationTests.Endpoints;

public class TransactionEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    // Fictional, Luhn-valid, simulator BIN 999999 (see appsettings.json).
    private const string SimulatorPan = "9999991234567893";
    private const string NonSimulatorPan = "4111111111111111";

    private readonly HttpClient _client;

    public TransactionEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    internal static object PurchaseBody(decimal amount = 25.50m, string cardNumber = SimulatorPan) => new
    {
        merchantId = "MERCH-001",
        terminalId = "TERM-0001",
        amount,
        currency = "EUR",
        cardNumber,
        merchantReference = "ORDER-123"
    };

    [Fact]
    public async Task CreatePurchase_Approved_Returns201WithMaskedPanAndLocation()
    {
        var response = await _client.PostAsJsonAsync("/api/transactions/purchases", PurchaseBody());
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.DoesNotContain(SimulatorPan, raw);

        using var json = JsonDocument.Parse(raw);
        var root = json.RootElement;
        var id = root.GetProperty("id").GetGuid();

        Assert.Equal($"/api/transactions/{id}", response.Headers.Location?.AbsolutePath);
        Assert.Equal("Purchase", root.GetProperty("type").GetString());
        Assert.Equal("Approved", root.GetProperty("status").GetString());
        Assert.Equal("Completed", root.GetProperty("processingOutcome").GetString());
        Assert.Equal(25.50m, root.GetProperty("amount").GetDecimal());
        Assert.Equal("EUR", root.GetProperty("currency").GetString());
        Assert.Equal("999999******7893", root.GetProperty("maskedPan").GetString());
        Assert.Equal("00", root.GetProperty("acquirerResponse").GetProperty("responseCode").GetString());
        Assert.True(root.GetProperty("simulated").GetBoolean());
        Assert.Equal(4, root.GetProperty("events").GetArrayLength());
        Assert.Equal("TransactionCreated", root.GetProperty("events")[0].GetProperty("type").GetString());
        Assert.False(response.Headers.Contains("Idempotent-Replayed"));
    }

    [Fact]
    public async Task CreatePurchase_InvalidInput_Returns400ValidationProblem()
    {
        var response = await _client.PostAsJsonAsync("/api/transactions/purchases", new
        {
            merchantId = "",
            terminalId = "TERM-0001",
            amount = 10.123m,
            currency = "JPY",
            cardNumber = SimulatorPan
        });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var errors = json.RootElement.GetProperty("errors");
        Assert.True(errors.TryGetProperty("merchantId", out _));
        Assert.True(errors.TryGetProperty("amount", out _));
        Assert.True(errors.TryGetProperty("currency", out _));
        Assert.False(errors.TryGetProperty("cardNumber", out _));
    }

    [Fact]
    public async Task CreatePurchase_NonSimulatorCard_Returns400WithoutEchoingCard()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/transactions/purchases", PurchaseBody(cardNumber: NonSimulatorPan));
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("cardNumber", raw);
        Assert.DoesNotContain(NonSimulatorPan, raw);
    }

    [Fact]
    public async Task CreatePurchase_MalformedJson_Returns400()
    {
        var content = new StringContent($"{{\"cardNumber\":\"{SimulatorPan}\",", System.Text.Encoding.UTF8, "application/json");

        var response = await _client.PostAsync("/api/transactions/purchases", content);
        var raw = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.DoesNotContain(SimulatorPan, raw);
    }

    [Fact]
    public async Task CreatePurchase_SameIdempotencyKey_ReplaysOriginal()
    {
        var key = Guid.NewGuid().ToString();

        var first = await PostWithKeyAsync(PurchaseBody(), key);
        var second = await PostWithKeyAsync(PurchaseBody(), key);

        Assert.Equal(HttpStatusCode.Created, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);
        Assert.Equal("true", second.Headers.GetValues("Idempotent-Replayed").Single());

        var firstId = (await first.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        var secondId = (await second.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("id").GetGuid();
        Assert.Equal(firstId, secondId);
    }

    [Fact]
    public async Task CreatePurchase_SameIdempotencyKeyDifferentPayload_Returns409()
    {
        var key = Guid.NewGuid().ToString();

        await PostWithKeyAsync(PurchaseBody(10m), key);
        var conflict = await PostWithKeyAsync(PurchaseBody(20m), key);

        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        var problem = await conflict.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("idempotency_key_conflict", problem.GetProperty("code").GetString());
    }

    [Fact]
    public async Task CreatePurchase_InvalidIdempotencyKey_Returns400()
    {
        var response = await PostWithKeyAsync(PurchaseBody(), new string('k', 65));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.True(problem.GetProperty("errors").TryGetProperty("Idempotency-Key", out _));
    }

    [Fact]
    public async Task GetTransaction_Existing_Returns200()
    {
        var created = await _client.PostAsJsonAsync("/api/transactions/purchases", PurchaseBody());

        var response = await _client.GetAsync(created.Headers.Location);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", body.GetProperty("status").GetString());
        Assert.True(body.GetProperty("simulated").GetBoolean());
    }

    [Fact]
    public async Task GetTransaction_Unknown_Returns404Problem()
    {
        var response = await _client.GetAsync($"/api/transactions/{Guid.NewGuid()}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    private Task<HttpResponseMessage> PostWithKeyAsync(object body, string key)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/transactions/purchases")
        {
            Content = JsonContent.Create(body)
        };
        request.Headers.Add("Idempotency-Key", key);
        return _client.SendAsync(request);
    }
}

public class DecliningTransactionEndpointsTests : IClassFixture<DecliningWebApplicationFactory>
{
    private readonly HttpClient _client;

    public DecliningTransactionEndpointsTests(DecliningWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task CreatePurchase_AboveDeclineThreshold_Returns201Declined()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/transactions/purchases", TransactionEndpointsTests.PurchaseBody(100.01m));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Declined", body.GetProperty("status").GetString());
        Assert.Equal("Completed", body.GetProperty("processingOutcome").GetString());
        Assert.Equal("51", body.GetProperty("acquirerResponse").GetProperty("responseCode").GetString());
    }

    [Fact]
    public async Task CreatePurchase_AtDeclineThreshold_IsApproved()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/transactions/purchases", TransactionEndpointsTests.PurchaseBody(100.00m));

        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal("Approved", body.GetProperty("status").GetString());
    }
}

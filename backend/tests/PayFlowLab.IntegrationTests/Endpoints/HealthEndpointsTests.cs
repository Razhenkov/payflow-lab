using System.Net;
using System.Net.Http.Json;

namespace PayFlowLab.IntegrationTests.Endpoints;

public class HealthEndpointsTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly HttpClient _client;

    public HealthEndpointsTests(CustomWebApplicationFactory factory)
    {
        _client = factory.CreateClient();
    }

    [Fact]
    public async Task GetHealth_ReturnsOkWithHealthyStatus()
    {
        var response = await _client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<HealthResponseDto>();

        Assert.NotNull(body);
        Assert.Equal("Healthy", body!.Status);
    }

    private sealed record HealthResponseDto(string Status);
}

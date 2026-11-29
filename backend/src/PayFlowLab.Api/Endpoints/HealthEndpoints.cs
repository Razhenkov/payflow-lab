namespace PayFlowLab.Api.Endpoints;

public static class HealthEndpoints
{
    public static IEndpointRouteBuilder MapHealthEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", () => Results.Ok(new HealthResponse("Healthy")))
            .WithName("GetHealth")
            .WithDescription("Returns the liveness status of the API. Does not check database connectivity.");

        return app;
    }
}

public record HealthResponse(string Status);

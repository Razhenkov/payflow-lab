using Microsoft.AspNetCore.Mvc.Testing;
using PayFlowLab.IntegrationTests.Infrastructure;

namespace PayFlowLab.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>Extra configuration values for derived factories.</summary>
    protected virtual IReadOnlyDictionary<string, string?> AdditionalSettings { get; } =
        new Dictionary<string, string?>();

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        // UseSetting (not ConfigureAppConfiguration) so the values are already visible while
        // Program.cs registers services: AddInfrastructure reads the connection string eagerly.
        // ConfigureAppConfiguration overrides are only applied when the app is built.

        // Shared Testcontainers PostgreSQL instance. The host runs in Development, so
        // startup also applies migrations (a no-op after the first run).
        builder.UseSetting("ConnectionStrings:DefaultConnection", PostgresDatabase.ConnectionString);

        foreach (var (key, value) in AdditionalSettings)
        {
            builder.UseSetting(key, value);
        }
    }
}

/// <summary>Configures the simulator to decline amounts above 100.00.</summary>
public sealed class DecliningWebApplicationFactory : CustomWebApplicationFactory
{
    protected override IReadOnlyDictionary<string, string?> AdditionalSettings { get; } =
        new Dictionary<string, string?> { ["AcquirerSimulator:DeclineAboveAmount"] = "100.00" };
}

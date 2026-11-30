using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace PayFlowLab.IntegrationTests;

public class CustomWebApplicationFactory : WebApplicationFactory<Program>
{
    /// <summary>Extra configuration values for derived factories.</summary>
    protected virtual IReadOnlyDictionary<string, string?> AdditionalSettings { get; } =
        new Dictionary<string, string?>();

    protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Host=invalid-test-host;Port=5432;Database=payflowlab_test;Username=test;Password=test"
            };

            foreach (var (key, value) in AdditionalSettings)
            {
                settings[key] = value;
            }

            configBuilder.AddInMemoryCollection(settings);
        });
    }
}

/// <summary>Configures the simulator to decline amounts above 100.00.</summary>
public sealed class DecliningWebApplicationFactory : CustomWebApplicationFactory
{
    protected override IReadOnlyDictionary<string, string?> AdditionalSettings { get; } =
        new Dictionary<string, string?> { ["AcquirerSimulator:DeclineAboveAmount"] = "100.00" };
}

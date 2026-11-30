using Microsoft.Extensions.Options;

namespace PayFlowLab.IntegrationTests;

public class StartupConfigurationTests
{
    [Fact]
    public void InvalidTransactionProcessingOptions_FailStartup()
    {
        using var factory = new SettingsFactory(new Dictionary<string, string?>
        {
            ["TransactionProcessing:AcquirerTimeoutSeconds"] = "0"
        });

        var ex = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        Assert.Contains("AcquirerTimeoutSeconds", ex.Message);
    }

    [Fact]
    public void InvalidAcquirerSimulatorOptions_FailStartup()
    {
        using var factory = new SettingsFactory(new Dictionary<string, string?>
        {
            ["AcquirerSimulator:DeclineAboveAmount"] = "-5"
        });

        var ex = Assert.Throws<OptionsValidationException>(() => factory.CreateClient());
        Assert.Contains("DeclineAboveAmount", ex.Message);
    }

    private sealed class SettingsFactory(IReadOnlyDictionary<string, string?> settings) : CustomWebApplicationFactory
    {
        protected override IReadOnlyDictionary<string, string?> AdditionalSettings => settings;
    }
}

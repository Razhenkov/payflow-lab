using PayFlowLab.Application.Transactions.Abstractions;
using PayFlowLab.Infrastructure.AcquirerSimulator;

namespace PayFlowLab.UnitTests.Infrastructure;

public class BasicAcquirerSimulatorTests
{
    private static AuthorizationRequest Request(decimal amount, Guid? id = null) =>
        new(id ?? Guid.NewGuid(), "MERCH-001", "TERM-0001", amount, "EUR", "999999******7893");

    [Fact]
    public async Task DefaultOptions_AlwaysApprove()
    {
        var simulator = new BasicAcquirerSimulator(new AcquirerSimulatorOptions());

        var response = await simulator.AuthorizeAsync(Request(999_999.99m), CancellationToken.None);

        Assert.True(response.Approved);
        Assert.Equal("00", response.ResponseCode);
        Assert.Matches("^[0-9A-F]{6}$", response.AuthorizationCode);
    }

    [Theory]
    [InlineData("100.00", true)]
    [InlineData("100.01", false)]
    public async Task DeclineAboveAmount_DeclinesStrictlyAboveThreshold(string amount, bool approved)
    {
        var simulator = new BasicAcquirerSimulator(new AcquirerSimulatorOptions { DeclineAboveAmount = 100m });

        var response = await simulator.AuthorizeAsync(
            Request(decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture)),
            CancellationToken.None);

        Assert.Equal(approved, response.Approved);
        Assert.Equal(approved ? "00" : "51", response.ResponseCode);
        if (!approved)
        {
            Assert.Null(response.AuthorizationCode);
        }
    }

    [Fact]
    public async Task AuthorizationCode_IsDeterministicPerTransaction()
    {
        var simulator = new BasicAcquirerSimulator(new AcquirerSimulatorOptions());
        var id = Guid.NewGuid();

        var first = await simulator.AuthorizeAsync(Request(1m, id), CancellationToken.None);
        var second = await simulator.AuthorizeAsync(Request(1m, id), CancellationToken.None);

        Assert.Equal(first.AuthorizationCode, second.AuthorizationCode);
    }

    [Fact]
    public async Task CancelledToken_Throws()
    {
        var simulator = new BasicAcquirerSimulator(new AcquirerSimulatorOptions());

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => simulator.AuthorizeAsync(Request(1m), new CancellationToken(canceled: true)));
    }

    [Theory]
    [InlineData(null, true)]
    [InlineData(50, true)]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    public void Options_Validate(int? declineAbove, bool valid)
    {
        var options = new AcquirerSimulatorOptions { DeclineAboveAmount = declineAbove };

        Assert.Equal(valid, options.Validate().Count == 0);
    }
}

using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.UnitTests.Domain.Transactions;

public class MaskedPanTests
{
    [Theory]
    [InlineData(TestData.SimulatorPan, "999999******7893")]
    [InlineData(TestData.ShortSimulatorPan, "999999***4562")]
    [InlineData(TestData.LongSimulatorPan, "999999*********0124")]
    public void FromPan_KeepsFirstSixAndLastFour(string pan, string expected)
    {
        var masked = MaskedPan.FromPan(pan);

        Assert.Equal(expected, masked.Value);
        Assert.Equal(expected, masked.ToString());
    }

    [Theory]
    [InlineData("")]
    [InlineData("999999123456")]          // 12 digits
    [InlineData("99999912345678901234")]  // 20 digits
    [InlineData("9999 9912 3456 7893")]
    [InlineData("99999912345678a3")]
    public void FromPan_WithInvalidInput_ThrowsWithoutEchoingInput(string pan)
    {
        var ex = Assert.Throws<DomainException>(() => MaskedPan.FromPan(pan));

        if (pan.Length > 0)
        {
            Assert.DoesNotContain(pan, ex.Message);
        }
    }
}

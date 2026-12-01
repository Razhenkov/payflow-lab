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

    [Theory]
    [InlineData("999999******7893")]
    [InlineData("999999***4562")]
    [InlineData("999999*********0124")]
    public void FromMasked_RestoresMaskedValue(string masked)
    {
        var restored = MaskedPan.FromMasked(masked);

        Assert.Equal(masked, restored.Value);
        Assert.Equal(MaskedPan.FromPan(TestData.SimulatorPan), MaskedPan.FromMasked("999999******7893"));
    }

    [Theory]
    [InlineData(TestData.SimulatorPan)]        // a full card number is never accepted
    [InlineData(TestData.LongSimulatorPan)]
    [InlineData("")]
    [InlineData("999999**7893")]               // too short
    [InlineData("999999**********7893")]       // too long
    [InlineData("999999***1**7893")]           // digit inside the masked part
    [InlineData("99999*******7893")]           // masked part starts too early
    [InlineData("999999******789*")]           // suffix not all digits
    [InlineData("99a999******7893")]           // prefix not all digits
    public void FromMasked_WithInvalidInput_ThrowsWithoutEchoingInput(string value)
    {
        var ex = Assert.Throws<DomainException>(() => MaskedPan.FromMasked(value));

        if (value.Length > 0)
        {
            Assert.DoesNotContain(value, ex.Message);
        }
    }
}

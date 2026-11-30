using PayFlowLab.Application.Transactions;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class CardNumberRulesTests
{
    [Theory]
    [InlineData(TestData.SimulatorPan)]
    [InlineData(TestData.OtherSimulatorPan)]
    [InlineData(TestData.ShortSimulatorPan)]
    [InlineData(TestData.LongSimulatorPan)]
    [InlineData(TestData.NonSimulatorPan)]
    public void IsLuhnValid_ReturnsTrueForValidNumbers(string pan)
    {
        Assert.True(CardNumberRules.IsLuhnValid(pan));
    }

    [Theory]
    [InlineData(TestData.LuhnInvalidPan)]
    [InlineData("")]
    [InlineData("99999912345678a3")]
    [InlineData("9999 9912 3456 7893")]
    public void IsLuhnValid_ReturnsFalseForInvalidInput(string pan)
    {
        Assert.False(CardNumberRules.IsLuhnValid(pan));
    }

    [Theory]
    [InlineData(TestData.SimulatorPan, true)]
    [InlineData(TestData.NonSimulatorPan, false)]
    [InlineData("9999881234567890", false)]
    public void HasSimulatorPrefix_ChecksConfiguredPrefixes(string pan, bool expected)
    {
        Assert.Equal(expected, CardNumberRules.HasSimulatorPrefix(pan, [TestData.SimulatorBin]));
    }

    [Fact]
    public void HasSimulatorPrefix_IgnoresEmptyPrefixes()
    {
        Assert.False(CardNumberRules.HasSimulatorPrefix(TestData.NonSimulatorPan, [""]));
    }
}

using PayFlowLab.Application.Transactions;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class IdentifierRulesTests
{
    [Theory]
    [InlineData("M")]
    [InlineData("MERCH-001")]
    [InlineData("TERM_0001")]
    [InlineData("5421e1f7-6f5c-4a78-837d-16a073f15f89")]
    public void IsValid_AcceptsAllowedIdentifiers(string value)
    {
        Assert.True(IdentifierRules.IsValid(value));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("MERCH 001")]
    [InlineData("TERM/1")]
    [InlineData("MÉRCH")]
    [InlineData("5421e1f7-6f5c-4a78-837d-16a073f15f89X")]
    public void IsValid_RejectsInvalidIdentifiers(string? value)
    {
        Assert.False(IdentifierRules.IsValid(value));
    }
}

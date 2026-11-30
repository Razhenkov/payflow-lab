using PayFlowLab.Domain.Common;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.UnitTests.Domain.Transactions;

public class MoneyTests
{
    private static readonly Currency Eur = Currency.Create("EUR");

    [Theory]
    [InlineData("0.01")]
    [InlineData("25.5")]
    [InlineData("25.50")]
    [InlineData("999999.99")]
    public void Create_WithValidAmount_Succeeds(string amount)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        var money = Money.Create(value, Eur);

        Assert.Equal(value, money.Amount);
        Assert.Equal("EUR", money.Currency.Code);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-1.00")]
    [InlineData("1000000.00")]
    [InlineData("10.001")]
    public void Create_WithInvalidAmount_Throws(string amount)
    {
        var value = decimal.Parse(amount, System.Globalization.CultureInfo.InvariantCulture);

        Assert.Throws<DomainException>(() => Money.Create(value, Eur));
    }

    [Theory]
    [InlineData("EUR", "EUR")]
    [InlineData("usd", "USD")]
    [InlineData(" gbp ", "GBP")]
    public void Currency_Create_NormalisesSupportedCodes(string input, string expected)
    {
        Assert.Equal(expected, Currency.Create(input).Code);
    }

    [Theory]
    [InlineData("")]
    [InlineData("EU")]
    [InlineData("JPY")]
    [InlineData("EURO")]
    public void Currency_Create_RejectsUnsupportedCodes(string input)
    {
        Assert.False(Currency.IsSupported(input));
        Assert.Throws<DomainException>(() => Currency.Create(input));
    }
}

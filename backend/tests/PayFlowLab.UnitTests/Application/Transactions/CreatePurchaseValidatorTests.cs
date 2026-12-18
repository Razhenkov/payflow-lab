using PayFlowLab.Application.Transactions;
using PayFlowLab.Application.Transactions.CreatePurchase;

namespace PayFlowLab.UnitTests.Application.Transactions;

public class CreatePurchaseValidatorTests
{
    private readonly CreatePurchaseValidator _validator = new(new TransactionProcessingOptions
    {
        SimulatorBinPrefixes = [TestData.SimulatorBin]
    });

    private static CreatePurchaseCommand Valid() => new(
        "MERCH-001", "TERM_0001", 25.50m, "EUR", TestData.SimulatorPan, "ORDER-1", "key-1");

    [Fact]
    public void Validate_ValidCommand_ReturnsNoErrors()
    {
        Assert.Empty(_validator.Validate(Valid()));
    }

    [Fact]
    public void Validate_OptionalFieldsOmitted_ReturnsNoErrors()
    {
        Assert.Empty(_validator.Validate(Valid() with { MerchantReference = null }));
    }

    [Fact]
    public void Validate_GuidIdentifiers_ReturnsNoErrors()
    {
        var command = Valid() with
        {
            MerchantId = "5421e1f7-6f5c-4a78-837d-16a073f15f89",
            TerminalId = "783592fe-4c9f-4f01-b5a2-a1ddb96cbb54"
        };

        Assert.Empty(_validator.Validate(command));
    }

    [Fact]
    public void Validate_AllRequiredMissing_ReportsEachField()
    {
        var errors = _validator.Validate(new CreatePurchaseCommand(null, null, null, null, null, null, null));

        Assert.Equal(
            [CreatePurchaseValidator.IdempotencyKeyField, "amount", "cardNumber", "currency", "merchantId", "terminalId"],
            errors.Keys.Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Validate_MissingIdempotencyKey_ReportsRequired(string? key)
    {
        var errors = _validator.Validate(Valid() with { IdempotencyKey = key });

        var message = Assert.Single(Assert.Single(errors, e => e.Key == CreatePurchaseValidator.IdempotencyKeyField).Value);
        Assert.Contains("required", message);
        Assert.Single(errors);
    }

    public static TheoryData<CreatePurchaseCommand, string> InvalidCommands() => new()
    {
        { Valid() with { MerchantId = "MERCH 001" }, "merchantId" },
        { Valid() with { MerchantId = new string('M', 37) }, "merchantId" },
        { Valid() with { TerminalId = "TERM/1" }, "terminalId" },
        { Valid() with { Amount = 0m }, "amount" },
        { Valid() with { Amount = -5m }, "amount" },
        { Valid() with { Amount = 1_000_000m }, "amount" },
        { Valid() with { Amount = 1.234m }, "amount" },
        { Valid() with { Currency = "JPY" }, "currency" },
        { Valid() with { Currency = "" }, "currency" },
        { Valid() with { CardNumber = "123" }, "cardNumber" },
        { Valid() with { CardNumber = "9999 9912 3456 7893" }, "cardNumber" },
        { Valid() with { CardNumber = TestData.LuhnInvalidPan }, "cardNumber" },
        { Valid() with { CardNumber = TestData.NonSimulatorPan }, "cardNumber" },
        { Valid() with { MerchantReference = new string('R', 65) }, "merchantReference" },
        { Valid() with { IdempotencyKey = "" }, CreatePurchaseValidator.IdempotencyKeyField },
        { Valid() with { IdempotencyKey = "has space" }, CreatePurchaseValidator.IdempotencyKeyField },
        { Valid() with { IdempotencyKey = new string('k', 65) }, CreatePurchaseValidator.IdempotencyKeyField },
    };

    [Theory]
    [MemberData(nameof(InvalidCommands))]
    public void Validate_InvalidField_ReportsOnlyThatField(CreatePurchaseCommand command, string field)
    {
        var errors = _validator.Validate(command);

        Assert.Equal([field], errors.Keys);
    }

    [Theory]
    [InlineData(TestData.NonSimulatorPan)]
    [InlineData(TestData.LuhnInvalidPan)]
    [InlineData("99999912345678a3")]
    public void Validate_CardErrors_NeverEchoCardNumber(string cardNumber)
    {
        var errors = _validator.Validate(Valid() with { CardNumber = cardNumber });

        var messages = errors.SelectMany(e => e.Value).ToArray();
        Assert.NotEmpty(messages);
        Assert.All(messages, m => Assert.DoesNotContain(cardNumber, m));
    }

    [Fact]
    public void Command_ToString_RedactsCardNumber()
    {
        Assert.DoesNotContain(TestData.SimulatorPan, Valid().ToString());
    }
}

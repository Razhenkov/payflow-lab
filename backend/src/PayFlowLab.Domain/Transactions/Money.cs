using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// A positive monetary amount in an explicit currency.
/// </summary>
public sealed record Money
{
    public const decimal MaxAmount = 999_999.99m;
    public const int MaxDecimalPlaces = 2;

    public decimal Amount { get; }
    public Currency Currency { get; }

    private Money(decimal amount, Currency currency)
    {
        Amount = amount;
        Currency = currency;
    }

    public static bool HasValidPrecision(decimal amount) =>
        decimal.Round(amount, MaxDecimalPlaces) == amount;

    public static Money Create(decimal amount, Currency currency)
    {
        ArgumentNullException.ThrowIfNull(currency);

        if (amount <= 0)
        {
            throw new DomainException("Amount must be greater than zero.");
        }

        if (amount > MaxAmount)
        {
            throw new DomainException($"Amount must not exceed {MaxAmount}.");
        }

        if (!HasValidPrecision(amount))
        {
            throw new DomainException($"Amount must have at most {MaxDecimalPlaces} decimal places.");
        }

        return new Money(amount, currency);
    }

    public override string ToString() => $"{Amount:0.00} {Currency.Code}";
}

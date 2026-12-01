using System.Text.RegularExpressions;
using PayFlowLab.Domain.Transactions;

namespace PayFlowLab.Application.Transactions.CreatePurchase;

/// <summary>
/// Validates a <see cref="CreatePurchaseCommand"/>. Error messages never contain the card number.
/// Field keys match the JSON property names (and the header name for the idempotency key).
/// </summary>
public sealed partial class CreatePurchaseValidator
{
    public const string IdempotencyKeyField = "Idempotency-Key";

    private const int MaxIdentifierLength = 32;
    private const int MaxMerchantReferenceLength = 64;
    private const int MaxIdempotencyKeyLength = 64;

    private readonly TransactionProcessingOptions _options;

    public CreatePurchaseValidator(TransactionProcessingOptions options)
    {
        _options = options;
    }

    public IReadOnlyDictionary<string, string[]> Validate(CreatePurchaseCommand command)
    {
        var errors = new Dictionary<string, List<string>>();

        void Add(string field, string message)
        {
            if (!errors.TryGetValue(field, out var list))
            {
                errors[field] = list = [];
            }

            list.Add(message);
        }

        ValidateIdentifier(command.MerchantId, "merchantId", Add);
        ValidateIdentifier(command.TerminalId, "terminalId", Add);

        if (command.Amount is not { } amount)
        {
            Add("amount", "Amount is required.");
        }
        else if (amount <= 0)
        {
            Add("amount", "Amount must be greater than zero.");
        }
        else if (amount > Money.MaxAmount)
        {
            Add("amount", $"Amount must not exceed {Money.MaxAmount}.");
        }
        else if (!Money.HasValidPrecision(amount))
        {
            Add("amount", $"Amount must have at most {Money.MaxDecimalPlaces} decimal places.");
        }

        if (string.IsNullOrWhiteSpace(command.Currency))
        {
            Add("currency", "Currency is required.");
        }
        else if (!Currency.IsSupported(command.Currency))
        {
            Add("currency", $"Currency must be one of: {string.Join(", ", Currency.Supported)}.");
        }

        ValidateCardNumber(command.CardNumber, Add);

        if (command.MerchantReference is { Length: > MaxMerchantReferenceLength })
        {
            Add("merchantReference", $"Merchant reference must not exceed {MaxMerchantReferenceLength} characters.");
        }

        // Required: without a key a client retry (e.g. after a network timeout) would create a duplicate purchase.
        if (string.IsNullOrEmpty(command.IdempotencyKey))
        {
            Add(IdempotencyKeyField, $"The {IdempotencyKeyField} header is required.");
        }
        else if (command.IdempotencyKey.Length > MaxIdempotencyKeyLength
                 || !command.IdempotencyKey.All(c => c is >= '!' and <= '~'))
        {
            Add(IdempotencyKeyField,
                $"Idempotency key must be 1-{MaxIdempotencyKeyLength} visible ASCII characters.");
        }

        return errors.ToDictionary(e => e.Key, e => e.Value.ToArray());
    }

    private static void ValidateIdentifier(string? value, string field, Action<string, string> add)
    {
        if (string.IsNullOrEmpty(value))
        {
            add(field, $"{field} is required.");
        }
        else if (value.Length > MaxIdentifierLength || !IdentifierPattern().IsMatch(value))
        {
            add(field, $"{field} must be 1-{MaxIdentifierLength} characters: letters, digits, '-' or '_'.");
        }
    }

    private void ValidateCardNumber(string? cardNumber, Action<string, string> add)
    {
        const string field = "cardNumber";

        if (string.IsNullOrEmpty(cardNumber))
        {
            add(field, "Card number is required.");
            return;
        }

        if (cardNumber.Length is < MaskedPan.MinPanLength or > MaskedPan.MaxPanLength
            || !CardNumberRules.IsDigitsOnly(cardNumber))
        {
            add(field, $"Card number must be {MaskedPan.MinPanLength}-{MaskedPan.MaxPanLength} digits.");
            return;
        }

        if (!CardNumberRules.HasSimulatorPrefix(cardNumber, _options.SimulatorBinPrefixes))
        {
            add(field, "Card number is not a simulated test card. Only simulator card ranges are accepted.");
            return;
        }

        if (!CardNumberRules.IsLuhnValid(cardNumber))
        {
            add(field, "Card number failed the Luhn check.");
        }
    }

    [GeneratedRegex("^[A-Za-z0-9_-]+$")]
    private static partial Regex IdentifierPattern();
}

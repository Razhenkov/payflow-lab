namespace PayFlowLab.Application.Transactions;

/// <summary>
/// Checks that a card number is a well-formed simulated test PAN.
/// </summary>
public static class CardNumberRules
{
    public static bool IsDigitsOnly(string value) => value.Length > 0 && value.All(char.IsAsciiDigit);

    public static bool IsLuhnValid(string digits)
    {
        if (!IsDigitsOnly(digits))
        {
            return false;
        }

        var sum = 0;
        var doubleDigit = false;

        for (var i = digits.Length - 1; i >= 0; i--)
        {
            var digit = digits[i] - '0';

            if (doubleDigit)
            {
                digit *= 2;
                if (digit > 9)
                {
                    digit -= 9;
                }
            }

            sum += digit;
            doubleDigit = !doubleDigit;
        }

        return sum % 10 == 0;
    }

    public static bool HasSimulatorPrefix(string digits, IEnumerable<string> allowedPrefixes) =>
        allowedPrefixes.Any(prefix => prefix.Length > 0 && digits.StartsWith(prefix, StringComparison.Ordinal));
}

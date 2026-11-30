using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// ISO 4217 alphabetic currency code from the set supported by the simulator.
/// </summary>
public sealed record Currency
{
    private static readonly HashSet<string> SupportedCodes = new(StringComparer.Ordinal) { "EUR", "USD", "GBP" };

    public static IReadOnlyCollection<string> Supported => SupportedCodes;

    public string Code { get; }

    private Currency(string code)
    {
        Code = code;
    }

    public static bool IsSupported(string? code) =>
        code is not null && SupportedCodes.Contains(code.Trim().ToUpperInvariant());

    public static Currency Create(string code)
    {
        if (!IsSupported(code))
        {
            throw new DomainException($"Currency '{code}' is not a supported ISO 4217 code.");
        }

        return new Currency(code.Trim().ToUpperInvariant());
    }

    public override string ToString() => Code;
}

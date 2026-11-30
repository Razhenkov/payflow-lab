using PayFlowLab.Domain.Common;

namespace PayFlowLab.Domain.Transactions;

/// <summary>
/// Masked form of a simulated card number (first 6 and last 4 digits visible).
/// The full number is never retained.
/// </summary>
public sealed record MaskedPan
{
    public const int MinPanLength = 13;
    public const int MaxPanLength = 19;

    private const int VisiblePrefixLength = 6;
    private const int VisibleSuffixLength = 4;

    public string Value { get; }

    private MaskedPan(string value)
    {
        Value = value;
    }

    public static MaskedPan FromPan(string pan)
    {
        if (string.IsNullOrEmpty(pan)
            || pan.Length is < MinPanLength or > MaxPanLength
            || !pan.All(char.IsAsciiDigit))
        {
            // Never include the input in the message.
            throw new DomainException($"Card number must be {MinPanLength}-{MaxPanLength} digits.");
        }

        var maskedLength = pan.Length - VisiblePrefixLength - VisibleSuffixLength;
        var masked = string.Concat(
            pan.AsSpan(0, VisiblePrefixLength),
            new string('*', maskedLength),
            pan.AsSpan(pan.Length - VisibleSuffixLength));

        return new MaskedPan(masked);
    }

    public override string ToString() => Value;
}

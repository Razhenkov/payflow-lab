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

    /// <summary>
    /// Restores a previously masked value (e.g. from storage). Rejects anything that is not in
    /// masked form, so a full card number can never be accepted through this path.
    /// </summary>
    public static MaskedPan FromMasked(string masked)
    {
        var minMasked = MinPanLength - VisiblePrefixLength - VisibleSuffixLength;
        var maxMasked = MaxPanLength - VisiblePrefixLength - VisibleSuffixLength;

        if (string.IsNullOrEmpty(masked)
            || masked.Length is < MinPanLength or > MaxPanLength)
        {
            throw new DomainException("Masked card number has an invalid length.");
        }

        var maskedLength = masked.Length - VisiblePrefixLength - VisibleSuffixLength;
        var prefix = masked.AsSpan(0, VisiblePrefixLength);
        var middle = masked.AsSpan(VisiblePrefixLength, maskedLength);
        var suffix = masked.AsSpan(masked.Length - VisibleSuffixLength);

        if (maskedLength < minMasked || maskedLength > maxMasked
            || !IsAllDigits(prefix) || !IsAllDigits(suffix) || middle.ContainsAnyExcept('*'))
        {
            // Never include the input in the message.
            throw new DomainException("Value is not a masked card number.");
        }

        return new MaskedPan(masked);
    }

    private static bool IsAllDigits(ReadOnlySpan<char> value)
    {
        foreach (var c in value)
        {
            if (!char.IsAsciiDigit(c))
            {
                return false;
            }
        }

        return true;
    }

    public override string ToString() => Value;
}

using System.Text.RegularExpressions;

namespace PayFlowLab.Application.Transactions;

/// <summary>
/// Format of merchant and terminal identifiers: 1-36 characters (fits a GUID), letters, digits, '-' or '_'.
/// </summary>
public static partial class IdentifierRules
{
    public const int MaxLength = 36;

    public static bool IsValid(string? value) =>
        !string.IsNullOrEmpty(value) && value.Length <= MaxLength && IdentifierPattern().IsMatch(value);

    public static string FormatMessage(string field) =>
        $"{field} must be 1-{MaxLength} characters: letters, digits, '-' or '_'.";

    [GeneratedRegex("^[A-Za-z0-9_-]+$")]
    private static partial Regex IdentifierPattern();
}

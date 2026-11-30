namespace PayFlowLab.Application.Transactions;

/// <summary>
/// Configuration for the transaction engine (section <c>TransactionProcessing</c>).
/// </summary>
public sealed class TransactionProcessingOptions
{
    public const string SectionName = "TransactionProcessing";

    /// <summary>Maximum time to wait for an acquirer response.</summary>
    public int AcquirerTimeoutSeconds { get; set; } = 10;

    /// <summary>
    /// Card number prefixes reserved for simulated cards. Card numbers outside these prefixes are rejected.
    /// Intentionally empty by default: configuration binding appends to arrays, so a built-in default could
    /// never be removed. Must be provided by configuration.
    /// </summary>
    public string[] SimulatorBinPrefixes { get; set; } = [];

    public TimeSpan AcquirerTimeout => TimeSpan.FromSeconds(AcquirerTimeoutSeconds);

    /// <summary>Returns a list of problems; empty when the options are valid.</summary>
    public IReadOnlyList<string> Validate()
    {
        var problems = new List<string>();

        if (AcquirerTimeoutSeconds is < 1 or > 300)
        {
            problems.Add($"{SectionName}:AcquirerTimeoutSeconds must be between 1 and 300.");
        }

        if (SimulatorBinPrefixes.Length == 0)
        {
            problems.Add($"{SectionName}:SimulatorBinPrefixes must contain at least one prefix.");
        }
        else if (SimulatorBinPrefixes.Any(p => p.Length is < 1 or > 8 || !p.All(char.IsAsciiDigit)))
        {
            problems.Add($"{SectionName}:SimulatorBinPrefixes entries must be 1-8 digits.");
        }

        return problems;
    }
}

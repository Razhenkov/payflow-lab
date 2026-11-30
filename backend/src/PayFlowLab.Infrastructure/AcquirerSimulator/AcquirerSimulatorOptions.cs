namespace PayFlowLab.Infrastructure.AcquirerSimulator;

/// <summary>
/// Configuration for the basic acquirer simulator (section <c>AcquirerSimulator</c>).
/// </summary>
public sealed class AcquirerSimulatorOptions
{
    public const string SectionName = "AcquirerSimulator";

    /// <summary>
    /// When set, amounts strictly above this value are declined with code 51. Null means always approve.
    /// </summary>
    public decimal? DeclineAboveAmount { get; set; }

    public IReadOnlyList<string> Validate() =>
        DeclineAboveAmount is <= 0
            ? [$"{SectionName}:DeclineAboveAmount must be greater than zero when set."]
            : [];
}

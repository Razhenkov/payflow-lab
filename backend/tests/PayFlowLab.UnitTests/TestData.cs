namespace PayFlowLab.UnitTests;

/// <summary>
/// Fictional, simulator-only test values. None of these are real card numbers.
/// </summary>
internal static class TestData
{
    public const string SimulatorBin = "999999";

    /// <summary>Luhn-valid, 16 digits, simulator BIN.</summary>
    public const string SimulatorPan = "9999991234567893";

    /// <summary>Luhn-valid, 16 digits, simulator BIN (different from <see cref="SimulatorPan"/>).</summary>
    public const string OtherSimulatorPan = "9999990000001236";

    /// <summary>Luhn-valid, 13 digits, simulator BIN.</summary>
    public const string ShortSimulatorPan = "9999991234562";

    /// <summary>Luhn-valid, 19 digits, simulator BIN.</summary>
    public const string LongSimulatorPan = "9999991234567890124";

    /// <summary>Simulator BIN but Luhn-invalid (last digit altered).</summary>
    public const string LuhnInvalidPan = "9999991234567894";

    /// <summary>Widely published Luhn-valid test number outside the simulator BIN range.</summary>
    public const string NonSimulatorPan = "4111111111111111";

    public static readonly DateTime Now = new(2026, 11, 29, 10, 0, 0, DateTimeKind.Utc);
}

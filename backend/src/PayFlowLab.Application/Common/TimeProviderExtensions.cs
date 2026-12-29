namespace PayFlowLab.Application.Common;

public static class TimeProviderExtensions
{
    /// <summary>
    /// Current UTC time truncated to whole microseconds, the precision PostgreSQL stores, so a response
    /// matches what is later read back.
    /// </summary>
    public static DateTime GetUtcNowMicroseconds(this TimeProvider timeProvider)
    {
        ArgumentNullException.ThrowIfNull(timeProvider);

        var now = timeProvider.GetUtcNow().UtcDateTime;
        return new DateTime(now.Ticks - (now.Ticks % TimeSpan.TicksPerMicrosecond), DateTimeKind.Utc);
    }
}

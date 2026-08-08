namespace StockMarketData.Worker;

public static class QuartzTimeZoneResolver
{
    public static TimeZoneInfo Resolve(string configuredTimeZoneId)
    {
        if (!string.IsNullOrWhiteSpace(configuredTimeZoneId))
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(configuredTimeZoneId);
            }
            catch (TimeZoneNotFoundException)
            {
                // fallback پایین‌تر بررسی می‌شود.
            }
            catch (InvalidTimeZoneException)
            {
                // fallback پایین‌تر بررسی می‌شود.
            }
        }

        var fallbackId = OperatingSystem.IsWindows()
            ? "Iran Standard Time"
            : "Asia/Tehran";

        return TimeZoneInfo.FindSystemTimeZoneById(fallbackId);
    }
}

using System.Globalization;

namespace StockMarketData.Application.Utilities;

public static class IranClock
{
    public static DateTimeOffset GetIranNow() => ConvertToIran(DateTimeOffset.UtcNow);

    public static DateTimeOffset ConvertToIran(DateTimeOffset value)
    {
        try
        {
            var timeZone = TimeZoneInfo.FindSystemTimeZoneById(
                OperatingSystem.IsWindows() ? "Iran Standard Time" : "Asia/Tehran");

            return TimeZoneInfo.ConvertTime(value, timeZone);
        }
        catch (TimeZoneNotFoundException)
        {
            return value.ToOffset(TimeSpan.FromHours(3.5));
        }
        catch (InvalidTimeZoneException)
        {
            return value.ToOffset(TimeSpan.FromHours(3.5));
        }
    }

    public static (DateOnly GregorianDate, string PersianDate) GetIranDates(DateTimeOffset value)
    {
        var iranTime = ConvertToIran(value);
        var local = iranTime.DateTime;

        var persianCalendar = new PersianCalendar();
        var persianDate = string.Format(
            CultureInfo.InvariantCulture,
            "{0:0000}/{1:00}/{2:00}",
            persianCalendar.GetYear(local),
            persianCalendar.GetMonth(local),
            persianCalendar.GetDayOfMonth(local));

        return (DateOnly.FromDateTime(local), persianDate);
    }
}

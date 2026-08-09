using System.Globalization;
using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Models;
using StockMarketData.Application.Utilities;
using StockMarketData.Infrastructure.External.CalendarData;

namespace StockMarketData.Infrastructure.External;

public sealed class OfficialIranCalendarProvider : IIranCalendarProvider
{
    private static readonly PersianCalendar PersianCalendar = new();
    private static readonly IReadOnlyDictionary<DateOnly, IranCalendarDayInfo> Days = BuildSupportedYears();

    public Task<IranCalendarDayInfo?> TryGetDayAsync(
        DateOnly gregorianDate,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Days.TryGetValue(gregorianDate, out var day);
        return Task.FromResult(day);
    }

    public Task<IReadOnlyList<IranCalendarDayInfo>> GetMonthAsync(
        int persianYear,
        int persianMonth,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (persianMonth is < 1 or > 12 || (persianYear != 1404 && persianYear != 1405))
        {
            return Task.FromResult<IReadOnlyList<IranCalendarDayInfo>>([]);
        }

        var result = Days.Values
            .Where(x => x.PersianYear == persianYear && x.PersianMonth == persianMonth)
            .OrderBy(x => x.PersianDay)
            .ToArray();

        return Task.FromResult<IReadOnlyList<IranCalendarDayInfo>>(result);
    }

    private static IReadOnlyDictionary<DateOnly, IranCalendarDayInfo> BuildSupportedYears()
    {
        var result = new Dictionary<DateOnly, IranCalendarDayInfo>();
        Build1404(result);
        Build1405(result);
        ValidateAnchors(result);
        return result;
    }

    private static void Build1404(IDictionary<DateOnly, IranCalendarDayInfo> result)
    {
        BuildYear(
            result,
            OfficialIranCalendar1404Data.PersianYear,
            OfficialIranCalendar1404Data.SourceTitle,
            dateFa => OfficialIranCalendar1404Data.OfficialHolidayReasons.ContainsKey(dateFa),
            dateFa => OfficialIranCalendar1404Data.OfficialHolidayReasons.TryGetValue(dateFa, out var reason)
                ? [reason]
                : [],
            OfficialIranCalendar1404Data.GetHijriDateText);
    }

    private static void Build1405(IDictionary<DateOnly, IranCalendarDayInfo> result)
    {
        BuildYear(
            result,
            OfficialIranCalendar1405Data.PersianYear,
            OfficialIranCalendar1405Data.SourceTitle,
            OfficialIranCalendar1405Data.OfficialHolidays.Contains,
            dateFa => OfficialIranCalendar1405Data.Events.TryGetValue(dateFa, out var events)
                ? events
                : [],
            OfficialIranCalendar1405Data.GetHijriDateText);
    }

    private static void BuildYear(
        IDictionary<DateOnly, IranCalendarDayInfo> result,
        int year,
        string sourceTitle,
        Func<string, bool> isHoliday,
        Func<string, IReadOnlyList<string>> getEvents,
        Func<int, int, string?> getHijriDateText)
    {
        for (var month = 1; month <= 12; month++)
        {
            var daysInMonth = PersianCalendar.GetDaysInMonth(year, month);
            for (var day = 1; day <= daysInMonth; day++)
            {
                var gregorianDate = DateOnly.FromDateTime(
                    PersianCalendar.ToDateTime(year, month, day, 0, 0, 0, 0));
                var dateFa = $"{year:0000}/{month:00}/{day:00}";

                result[gregorianDate] = new IranCalendarDayInfo(
                    gregorianDate,
                    dateFa,
                    year,
                    month,
                    day,
                    isHoliday(dateFa),
                    getEvents(dateFa),
                    getHijriDateText(month, day),
                    sourceTitle);
            }
        }
    }

    private static void ValidateAnchors(IReadOnlyDictionary<DateOnly, IranCalendarDayInfo> days)
    {
        static IranCalendarDayInfo Require(
            IReadOnlyDictionary<DateOnly, IranCalendarDayInfo> source,
            string persianDate)
        {
            if (!PersianDateParser.TryParse(persianDate, out var gregorianDate) ||
                !source.TryGetValue(gregorianDate, out var day))
            {
                throw new InvalidOperationException($"Official calendar anchor {persianDate} is missing.");
            }

            return day;
        }

        // 1404: برای Backfill، تعطیلات رسمی و مرز صفر/ربیع‌الاول کنترل می‌شود.
        if (!Require(days, "1404/05/23").IsHoliday ||
            !Require(days, "1404/05/31").IsHoliday ||
            !Require(days, "1404/06/02").IsHoliday ||
            !string.Equals(Require(days, "1404/06/02").HijriDateText, "30 صفر 1447", StringComparison.Ordinal) ||
            !string.Equals(Require(days, "1404/06/03").HijriDateText, "1 ربیع‌الاول 1447", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Official Iran calendar 1404 anchor validation failed.");
        }

        // 1405: در این سال صفر 29 روزه است؛ 30 صفر نباید تولید شود.
        var arbaeen = Require(days, "1405/05/13");
        var prophet = Require(days, "1405/05/21");
        var imamReza = Require(days, "1405/05/22");
        var askari = Require(days, "1405/05/30");
        var nextDay = Require(days, "1405/05/31");

        if (!arbaeen.IsHoliday || !prophet.IsHoliday || !imamReza.IsHoliday || !askari.IsHoliday || nextDay.IsHoliday ||
            !string.Equals(imamReza.HijriDateText, "29 صفر 1448", StringComparison.Ordinal) ||
            !string.Equals(Require(days, "1405/05/23").HijriDateText, "1 ربیع‌الاول 1448", StringComparison.Ordinal) ||
            !string.Equals(askari.HijriDateText, "8 ربیع‌الاول 1448", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Official Iran calendar 1405 anchor validation failed.");
        }
    }
}

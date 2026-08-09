using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Options;
using StockMarketData.Application.Utilities;

namespace StockMarketData.Api.Pages.Admin;

public sealed class CalendarModel(
    IIranCalendarProvider calendarProvider,
    IOptions<MarketDayProcessingOptions> marketDayOptions) : PageModel
{
    private static readonly PersianCalendar PersianCalendar = new();
    private static readonly string[] MonthNames =
    [
        "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
        "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"
    ];

    [BindProperty(SupportsGet = true)]
    public int? Year { get; set; }

    [BindProperty(SupportsGet = true)]
    public int? Month { get; set; }

    public int SelectedYear { get; private set; }
    public int SelectedMonth { get; private set; }
    public string SelectedMonthName => MonthNames[SelectedMonth - 1];
    public int LeadingBlankCount { get; private set; }
    public bool CalendarSourceAvailable { get; private set; }
    public string CalendarSourceTitle { get; private set; } = "داده رسمی برای این سال داخل برنامه ثبت نشده است.";
    public IReadOnlyList<CalendarDayView> Days { get; private set; } = [];
    public int PreviousYear { get; private set; }
    public int PreviousMonth { get; private set; }
    public int NextYear { get; private set; }
    public int NextMonth { get; private set; }

    public async Task OnGetAsync(CancellationToken cancellationToken)
    {
        ResolveSelectedMonth();
        ResolveNavigation();

        var officialDays = await calendarProvider.GetMonthAsync(
            SelectedYear,
            SelectedMonth,
            cancellationToken);
        CalendarSourceAvailable = officialDays.Count > 0;
        CalendarSourceTitle = officialDays.FirstOrDefault()?.SourceTitle ?? CalendarSourceTitle;
        var officialByDay = officialDays.ToDictionary(x => x.PersianDay);
        var manualClosedDates = BuildManualClosedDateSet(marketDayOptions.Value.ClosedDatesFa);

        var dayCount = PersianCalendar.GetDaysInMonth(SelectedYear, SelectedMonth);
        var result = new List<CalendarDayView>(dayCount);

        for (var day = 1; day <= dayCount; day++)
        {
            var dateTime = PersianCalendar.ToDateTime(
                SelectedYear,
                SelectedMonth,
                day,
                0,
                0,
                0,
                0);
            var gregorianDate = DateOnly.FromDateTime(dateTime);
            var dateFa = $"{SelectedYear:0000}/{SelectedMonth:00}/{day:00}";
            officialByDay.TryGetValue(day, out var official);

            var isMarketWeekend = gregorianDate.DayOfWeek is DayOfWeek.Thursday or DayOfWeek.Friday;
            var isManualMarketClosure = manualClosedDates.Contains(dateFa);
            var isOfficialHoliday = official?.IsHoliday == true;

            result.Add(new CalendarDayView(
                day,
                dateFa,
                gregorianDate,
                GetPersianWeekday(gregorianDate.DayOfWeek),
                official?.HijriDateText,
                isOfficialHoliday,
                isMarketWeekend,
                isManualMarketClosure,
                official?.Events ?? []));
        }

        Days = result;
        var firstDate = Days[0].GregorianDate;
        LeadingBlankCount = ((int)firstDate.DayOfWeek + 1) % 7;
    }

    private void ResolveSelectedMonth()
    {
        var todayIran = DateOnly.FromDateTime(IranClock.GetIranNow().DateTime);
        var todayFa = PersianDateParser.Format(todayIran).Split('/');
        var currentYear = int.Parse(todayFa[0], CultureInfo.InvariantCulture);
        var currentMonth = int.Parse(todayFa[1], CultureInfo.InvariantCulture);

        SelectedYear = Year is >= 1 and <= 3000 ? Year.Value : currentYear;
        SelectedMonth = Month is >= 1 and <= 12 ? Month.Value : currentMonth;
    }

    private void ResolveNavigation()
    {
        PreviousYear = SelectedMonth == 1 ? SelectedYear - 1 : SelectedYear;
        PreviousMonth = SelectedMonth == 1 ? 12 : SelectedMonth - 1;
        NextYear = SelectedMonth == 12 ? SelectedYear + 1 : SelectedYear;
        NextMonth = SelectedMonth == 12 ? 1 : SelectedMonth + 1;
    }

    private static HashSet<string> BuildManualClosedDateSet(IEnumerable<string> values)
    {
        var result = new HashSet<string>(StringComparer.Ordinal);
        foreach (var value in values)
        {
            if (!PersianDateParser.TryParse(value, out var date))
            {
                continue;
            }

            result.Add(PersianDateParser.Format(date));
        }

        return result;
    }

    private static string GetPersianWeekday(DayOfWeek dayOfWeek) => dayOfWeek switch
    {
        DayOfWeek.Saturday => "شنبه",
        DayOfWeek.Sunday => "یکشنبه",
        DayOfWeek.Monday => "دوشنبه",
        DayOfWeek.Tuesday => "سه‌شنبه",
        DayOfWeek.Wednesday => "چهارشنبه",
        DayOfWeek.Thursday => "پنجشنبه",
        DayOfWeek.Friday => "جمعه",
        _ => "-"
    };
}

public sealed record CalendarDayView(
    int PersianDay,
    string PersianDate,
    DateOnly GregorianDate,
    string WeekdayName,
    string? HijriDateText,
    bool IsOfficialHoliday,
    bool IsMarketWeekend,
    bool IsManualMarketClosure,
    IReadOnlyList<string> Events)
{
    public bool IsMarketClosed => IsOfficialHoliday || IsMarketWeekend || IsManualMarketClosure;
}

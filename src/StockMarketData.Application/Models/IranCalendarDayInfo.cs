namespace StockMarketData.Application.Models;

public sealed record IranCalendarDayInfo(
    DateOnly GregorianDate,
    string PersianDate,
    int PersianYear,
    int PersianMonth,
    int PersianDay,
    bool IsHoliday,
    IReadOnlyList<string> Events,
    string? HijriDateText = null,
    string? SourceTitle = null);

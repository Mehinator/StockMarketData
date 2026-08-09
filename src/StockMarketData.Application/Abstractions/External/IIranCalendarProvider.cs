using StockMarketData.Application.Models;

namespace StockMarketData.Application.Abstractions.External;

public interface IIranCalendarProvider
{
    Task<IranCalendarDayInfo?> TryGetDayAsync(
        DateOnly gregorianDate,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<IranCalendarDayInfo>> GetMonthAsync(
        int persianYear,
        int persianMonth,
        CancellationToken cancellationToken);
}

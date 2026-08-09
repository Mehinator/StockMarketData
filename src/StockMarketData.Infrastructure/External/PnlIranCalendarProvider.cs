using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Models;

namespace StockMarketData.Infrastructure.External;

[Obsolete("v0.5.0: تقویم PNLdev حذف شده است. از OfficialIranCalendarProvider استفاده کنید.")]
public sealed class PnlIranCalendarProvider : IIranCalendarProvider
{
    private readonly OfficialIranCalendarProvider _official = new();

    public Task<IranCalendarDayInfo?> TryGetDayAsync(
        DateOnly gregorianDate,
        CancellationToken cancellationToken) =>
        _official.TryGetDayAsync(gregorianDate, cancellationToken);

    public Task<IReadOnlyList<IranCalendarDayInfo>> GetMonthAsync(
        int persianYear,
        int persianMonth,
        CancellationToken cancellationToken) =>
        _official.GetMonthAsync(persianYear, persianMonth, cancellationToken);
}

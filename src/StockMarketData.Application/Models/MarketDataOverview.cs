namespace StockMarketData.Application.Models;

public sealed record MarketDataOverview(
    long RowCount,
    int TrackedDayCount,
    int PendingDayCount,
    int ProcessingDayCount,
    int CompletedDayCount,
    int ClosedDayCount,
    int RetryPendingDayCount,
    int FailedDayCount,
    DateOnly? FirstCompletedDate,
    string? FirstCompletedDateFa,
    DateOnly? LastCompletedDate,
    string? LastCompletedDateFa,
    int LastCompletedDayRowCount)
{
    public bool HasData => RowCount > 0;
    public int IncompleteDayCount => PendingDayCount + ProcessingDayCount + RetryPendingDayCount + FailedDayCount;
}

namespace StockMarketData.Application.Models;

public sealed record ApiQuotaStatus(
    DateOnly UsageDate,
    int MaximumRequestCount,
    int InternalRequestLimit,
    int ReservedRequestCount,
    int UsedRequestCount,
    int FailedRequestCount)
{
    public int RemainingRequestCount => Math.Max(0, InternalRequestLimit - ReservedRequestCount - UsedRequestCount);
}

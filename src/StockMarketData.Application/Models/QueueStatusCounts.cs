namespace StockMarketData.Application.Models;

public sealed record QueueStatusCounts(
    int Pending,
    int Processing,
    int Completed,
    int RetryPending,
    int Failed)
{
    public int Total => Pending + Processing + Completed + RetryPending + Failed;
}

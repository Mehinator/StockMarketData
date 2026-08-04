namespace StockMarketData.Application.Options;

public sealed class QueueProcessingOptions
{
    public const string SectionName = "QueueProcessing";

    public int DailyHistoryLimit { get; set; } = 440;
    public int HistoryDays { get; set; } = 250;
    public int MaxAttempts { get; set; } = 3;
    public int RetryDelayMinutes { get; set; } = 60;
    public int StaleProcessingMinutes { get; set; } = 30;
    public int MinimumReserveRequests { get; set; } = 20;
    public int DelayBetweenRequestsMilliseconds { get; set; } = 250;
}

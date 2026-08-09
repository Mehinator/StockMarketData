namespace StockMarketData.Application.Options;

public sealed class MarketDayProcessingOptions
{
    public const string SectionName = "MarketDayProcessing";

    public int MaxRequestsPerRun { get; set; } = 440;
    public int MaxAttempts { get; set; } = 3;
    public int RetryDelayMinutes { get; set; } = 60;
    public int StaleProcessingMinutes { get; set; } = 30;
    public int DelayBetweenRequestsMilliseconds { get; set; } = 250;
    public int CurrentDayReadyHourIran { get; set; } = 15;
    public int CurrentDayReadyMinuteIran { get; set; } = 10;
    public string[] ClosedDatesFa { get; set; } = [];

    public void Validate()
    {
        if (MaxRequestsPerRun is < 1 or > 480)
        {
            throw new InvalidOperationException("MarketDayProcessing:MaxRequestsPerRun باید بین 1 و 480 باشد.");
        }

        if (MaxAttempts is < 1 or > 20)
        {
            throw new InvalidOperationException("MarketDayProcessing:MaxAttempts باید بین 1 و 20 باشد.");
        }

        if (RetryDelayMinutes is < 1 or > 1440)
        {
            throw new InvalidOperationException("MarketDayProcessing:RetryDelayMinutes باید بین 1 و 1440 باشد.");
        }

        if (StaleProcessingMinutes is < 1 or > 1440)
        {
            throw new InvalidOperationException("MarketDayProcessing:StaleProcessingMinutes باید بین 1 و 1440 باشد.");
        }

        if (DelayBetweenRequestsMilliseconds is < 0 or > 10000)
        {
            throw new InvalidOperationException("MarketDayProcessing:DelayBetweenRequestsMilliseconds باید بین 0 و 10000 باشد.");
        }

        if (CurrentDayReadyHourIran is < 0 or > 23 || CurrentDayReadyMinuteIran is < 0 or > 59)
        {
            throw new InvalidOperationException("زمان آماده‌شدن داده روز جاری در MarketDayProcessing معتبر نیست.");
        }
    }
}

namespace StockMarketData.Worker;

public sealed class SchedulerOptions
{
    public const string SectionName = "Scheduler";

    public bool Enabled { get; set; } = true;

    public string DailyPipelineCron { get; set; } = "0 10 15 ? * *";

    public string TimeZoneId { get; set; } = "Asia/Tehran";

    public int MaxConcurrency { get; set; } = 4;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(DailyPipelineCron))
        {
            throw new InvalidOperationException(
                "Scheduler:DailyPipelineCron تنظیم نشده است.");
        }

        if (string.IsNullOrWhiteSpace(TimeZoneId))
        {
            throw new InvalidOperationException(
                "Scheduler:TimeZoneId تنظیم نشده است.");
        }

        if (MaxConcurrency is < 1 or > 32)
        {
            throw new InvalidOperationException(
                "Scheduler:MaxConcurrency باید بین 1 و 32 باشد.");
        }
    }
}

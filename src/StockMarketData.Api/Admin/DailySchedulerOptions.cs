namespace StockMarketData.Api.Admin;

public sealed class DailySchedulerOptions
{
    public const string SectionName = "DailyScheduler";

    public bool Enabled { get; set; } = true;
    public int IranHour { get; set; } = 15;
    public int IranMinute { get; set; } = 10;
    public bool RunOnStartupAfterScheduledTime { get; set; }
}

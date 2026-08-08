namespace StockMarketData.Application.Options;

public sealed class MonitoringOptions
{
    public const string SectionName = "Monitoring";

    public int HeartbeatIntervalSeconds { get; set; } = 30;
    public int OfflineAfterSeconds { get; set; } = 90;

    public void Validate()
    {
        if (HeartbeatIntervalSeconds is < 5 or > 300)
        {
            throw new InvalidOperationException(
                "Monitoring:HeartbeatIntervalSeconds must be between 5 and 300.");
        }

        if (OfflineAfterSeconds <= HeartbeatIntervalSeconds)
        {
            throw new InvalidOperationException(
                "Monitoring:OfflineAfterSeconds must be greater than HeartbeatIntervalSeconds.");
        }
    }
}

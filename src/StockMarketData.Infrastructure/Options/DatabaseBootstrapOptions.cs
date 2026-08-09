namespace StockMarketData.Infrastructure.Options;

public sealed class DatabaseBootstrapOptions
{
    public const string SectionName = "DatabaseBootstrap";

    public bool Enabled { get; set; } = true;

    public bool CreateDatabaseIfMissing { get; set; } = true;

    public int CommandTimeoutSeconds { get; set; } = 120;

    public int LockTimeoutSeconds { get; set; } = 60;

    public void Validate()
    {
        if (CommandTimeoutSeconds is < 5 or > 600)
        {
            throw new InvalidOperationException(
                "DatabaseBootstrap:CommandTimeoutSeconds must be between 5 and 600.");
        }

        if (LockTimeoutSeconds is < 1 or > 300)
        {
            throw new InvalidOperationException(
                "DatabaseBootstrap:LockTimeoutSeconds must be between 1 and 300.");
        }
    }
}

namespace StockMarketData.Application.Models;

public sealed record IngestionResult(
    bool Succeeded,
    bool QuotaExceeded,
    long? SyncRunId,
    long? StoredRecordId,
    int? HttpStatusCode,
    string Message)
{
    public static IngestionResult QuotaLimitReached() =>
        new(false, true, null, null, null, "سهمیه داخلی درخواست‌های امروز تکمیل شده است.");
}

namespace StockMarketData.Application.Models;

public sealed record QuotaReservation(
    long ApiDailyUsageId,
    DateOnly UsageDate);

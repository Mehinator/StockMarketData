namespace StockMarketData.Application.Models;

public sealed record OrchestrationResult(
    bool Succeeded,
    string Message,
    IngestionResult? SymbolsResult = null,
    QueueSeedResult? QueueSeedResult = null,
    IngestionResult? IndicatorsResult = null,
    QueueProcessingResult? QueueProcessingResult = null,
    HistoryParseResult? HistoryParseResult = null,
    MarketDaySyncResult? MarketDaySyncResult = null);

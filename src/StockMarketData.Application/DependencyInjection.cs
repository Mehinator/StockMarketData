using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using StockMarketData.Application.Options;
using StockMarketData.Application.Services;

namespace StockMarketData.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.Configure<QueueProcessingOptions>(
            configuration.GetSection(QueueProcessingOptions.SectionName));
        services.Configure<HistoryParsingOptions>(
            configuration.GetSection(HistoryParsingOptions.SectionName));
        services.Configure<MonitoringOptions>(
            configuration.GetSection(MonitoringOptions.SectionName));
        services.Configure<MarketDayProcessingOptions>(
            configuration.GetSection(MarketDayProcessingOptions.SectionName));
        services.Configure<PatternScannerOptions>(
            configuration.GetSection(PatternScannerOptions.SectionName));

        services.AddScoped<IIngestionService, IngestionService>();
        services.AddScoped<ISymbolQueueSeeder, SymbolQueueSeeder>();
        services.AddScoped<IHistoryQueueProcessor, HistoryQueueProcessor>();
        services.AddScoped<IHistoryParser, HistoryParser>();
        services.AddScoped<IMarketDayParser, MarketDayParser>();
        services.AddScoped<IMarketDaySyncService, MarketDaySyncService>();
        services.AddScoped<IIngestionOrchestrationService, IngestionOrchestrationService>();
        services.AddScoped<IAdminDashboardService, AdminDashboardService>();
        services.AddScoped<IPatternScannerService, PatternScannerService>();

        return services;
    }
}

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.External;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Infrastructure.External;
using StockMarketData.Infrastructure.Options;
using StockMarketData.Infrastructure.Persistence;
using StockMarketData.Infrastructure.Persistence.Bootstrap;
using StockMarketData.Infrastructure.Persistence.Repositories;

namespace StockMarketData.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("StockMarketDb")
            ?? throw new InvalidOperationException("ConnectionStrings:StockMarketDb تنظیم نشده است.");

        services.Configure<MarketDataProviderOptions>(
            configuration.GetSection(MarketDataProviderOptions.SectionName));
        services.Configure<ApiQuotaOptions>(
            configuration.GetSection(ApiQuotaOptions.SectionName));
        services.Configure<DatabaseBootstrapOptions>(
            configuration.GetSection(DatabaseBootstrapOptions.SectionName));

        services.AddSingleton<DatabaseBootstrapper>();

        services.AddDbContext<StockMarketDbContext>(options =>
            options.UseSqlServer(connectionString, sqlOptions =>
            {
                sqlOptions.EnableRetryOnFailure(3);
                sqlOptions.CommandTimeout(60);
            }));

        services.AddScoped<IApiQuotaService, ApiQuotaService>();
        services.AddScoped<ISyncRunRepository, SyncRunRepository>();
        services.AddScoped<IApiResponseRepository, ApiResponseRepository>();
        services.AddScoped<IDailyJsonSnapshotRepository, DailyJsonSnapshotRepository>();
        services.AddScoped<ISymbolSnapshotReader, SymbolSnapshotReader>();
        services.AddScoped<ISymbolHistoryQueueRepository, SymbolHistoryQueueRepository>();
        services.AddScoped<IHistoryParsingRepository, HistoryParsingRepository>();
        services.AddScoped<IMarketDayQueueRepository, MarketDayQueueRepository>();
        services.AddScoped<IMarketDayDataRepository, MarketDayDataRepository>();
        services.AddScoped<IPatternDataRepository, PatternDataRepository>();
        services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
        services.AddScoped<ISchedulerMonitoringRepository, SchedulerMonitoringRepository>();

        services.AddHttpClient<IMarketDataClient, MarketDataClient>((serviceProvider, client) =>
        {
            var providerOptions = serviceProvider
                .GetRequiredService<IOptions<MarketDataProviderOptions>>()
                .Value;

            client.BaseAddress = new Uri(providerOptions.BaseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(providerOptions.RequestTimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("StockMarketData/0.5.0");
        });

        // v0.5.0: تقویم رسمی 1404 و 1405 به صورت آفلاین از نسخه‌های نهایی مرکز تقویم دانشگاه تهران.
        // سرویس‌های تقویم شخص ثالث در تصمیم تعطیلی بازار دخالت ندارند.
        services.AddSingleton<IIranCalendarProvider, OfficialIranCalendarProvider>();

        // چون توکن SourceArena در QueryString ارسال می‌شود، لاگ پیش‌فرض HttpClient خاموش است.
        services.AddLogging(logging =>
            logging.AddFilter("System.Net.Http.HttpClient", LogLevel.None));

        return services;
    }
}

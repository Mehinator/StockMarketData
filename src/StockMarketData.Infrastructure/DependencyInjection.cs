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
        services.AddScoped<IAdminDashboardRepository, AdminDashboardRepository>();
        services.AddScoped<ISchedulerMonitoringRepository, SchedulerMonitoringRepository>();

        services.AddHttpClient<IMarketDataClient, MarketDataClient>((serviceProvider, client) =>
        {
            var providerOptions = serviceProvider
                .GetRequiredService<IOptions<MarketDataProviderOptions>>()
                .Value;

            client.BaseAddress = new Uri(providerOptions.BaseUrl, UriKind.Absolute);
            client.Timeout = TimeSpan.FromSeconds(providerOptions.RequestTimeoutSeconds);
            client.DefaultRequestHeaders.UserAgent.ParseAdd("StockMarketData/1.0");
        });

        // چون توکن در QueryString ارسال می‌شود، لاگ پیش‌فرض HttpClient کاملاً خاموش است.
        services.AddLogging(logging =>
            logging.AddFilter("System.Net.Http.HttpClient", LogLevel.None));

        return services;
    }
}

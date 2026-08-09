using Microsoft.Extensions.DependencyInjection;
using StockMarketData.Infrastructure.Persistence.Bootstrap;

namespace StockMarketData.Infrastructure;

public static class DatabaseInitializationExtensions
{
    public static Task InitializeStockMarketDatabaseAsync(
        this IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        var bootstrapper = services.GetRequiredService<DatabaseBootstrapper>();
        return bootstrapper.InitializeAsync(cancellationToken);
    }
}

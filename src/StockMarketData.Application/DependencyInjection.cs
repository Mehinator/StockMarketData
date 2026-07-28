using Microsoft.Extensions.DependencyInjection;
using StockMarketData.Application.Services;

namespace StockMarketData.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IIngestionService, IngestionService>();
        return services;
    }
}

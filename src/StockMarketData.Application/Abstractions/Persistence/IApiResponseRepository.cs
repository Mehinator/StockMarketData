using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IApiResponseRepository
{
    Task<long> AddAsync(ApiResponse apiResponse, CancellationToken cancellationToken);
}

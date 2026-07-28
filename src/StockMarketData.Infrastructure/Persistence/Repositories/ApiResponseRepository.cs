using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class ApiResponseRepository(StockMarketDbContext dbContext) : IApiResponseRepository
{
    public async Task<long> AddAsync(ApiResponse apiResponse, CancellationToken cancellationToken)
    {
        dbContext.ApiResponses.Add(apiResponse);
        await dbContext.SaveChangesAsync(cancellationToken);
        return apiResponse.ApiResponseId;
    }
}

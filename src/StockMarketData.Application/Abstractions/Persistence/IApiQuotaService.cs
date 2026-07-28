using StockMarketData.Application.Models;

namespace StockMarketData.Application.Abstractions.Persistence;

public interface IApiQuotaService
{
    Task<QuotaReservation?> TryReserveAsync(DateOnly usageDate, CancellationToken cancellationToken);
    Task CommitAsync(QuotaReservation reservation, bool failed, CancellationToken cancellationToken);
    Task ReleaseAsync(QuotaReservation reservation, CancellationToken cancellationToken);
}

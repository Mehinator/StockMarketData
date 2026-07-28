using System.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using StockMarketData.Application.Abstractions.Persistence;
using StockMarketData.Application.Models;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Infrastructure.Options;

namespace StockMarketData.Infrastructure.Persistence.Repositories;

public sealed class ApiQuotaService(
    StockMarketDbContext dbContext,
    IOptions<ApiQuotaOptions> options) : IApiQuotaService
{
    private readonly ApiQuotaOptions _options = options.Value;

    public async Task<QuotaReservation?> TryReserveAsync(
        DateOnly usageDate,
        CancellationToken cancellationToken)
    {
        ValidateOptions();

        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var usage = await dbContext.ApiDailyUsages
            .SingleOrDefaultAsync(x => x.UsageDate == usageDate, cancellationToken);

        if (usage is null)
        {
            var now = DateTimeOffset.UtcNow;
            usage = new ApiDailyUsage
            {
                UsageDate = usageDate,
                MaximumRequestCount = _options.MaximumRequestCount,
                InternalRequestLimit = _options.InternalRequestLimit,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            dbContext.ApiDailyUsages.Add(usage);
        }
        else
        {
            usage.MaximumRequestCount = _options.MaximumRequestCount;
            usage.InternalRequestLimit = _options.InternalRequestLimit;
        }

        if (usage.UsedRequestCount + usage.ReservedRequestCount >= usage.InternalRequestLimit)
        {
            await transaction.RollbackAsync(cancellationToken);
            return null;
        }

        usage.ReservedRequestCount++;
        usage.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return new QuotaReservation(usage.ApiDailyUsageId, usage.UsageDate);
    }

    public Task CommitAsync(
        QuotaReservation reservation,
        bool failed,
        CancellationToken cancellationToken) =>
        FinalizeAsync(reservation, consumed: true, failed: failed, cancellationToken: cancellationToken);

    public Task ReleaseAsync(
        QuotaReservation reservation,
        CancellationToken cancellationToken) =>
        FinalizeAsync(reservation, consumed: false, failed: false, cancellationToken: cancellationToken);

    private async Task FinalizeAsync(
        QuotaReservation reservation,
        bool consumed,
        bool failed,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(
            IsolationLevel.Serializable,
            cancellationToken);

        var usage = await dbContext.ApiDailyUsages.SingleAsync(
            x => x.ApiDailyUsageId == reservation.ApiDailyUsageId,
            cancellationToken);

        if (usage.ReservedRequestCount <= 0)
        {
            throw new InvalidOperationException("رزرو معتبری برای نهایی‌سازی سهمیه وجود ندارد.");
        }

        usage.ReservedRequestCount--;

        if (consumed)
        {
            usage.UsedRequestCount++;
            if (failed)
            {
                usage.FailedRequestCount++;
            }
        }

        usage.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    private void ValidateOptions()
    {
        if (_options.MaximumRequestCount <= 0)
        {
            throw new InvalidOperationException("ApiQuota:MaximumRequestCount باید بزرگ‌تر از صفر باشد.");
        }

        if (_options.InternalRequestLimit <= 0 ||
            _options.InternalRequestLimit > _options.MaximumRequestCount)
        {
            throw new InvalidOperationException(
                "ApiQuota:InternalRequestLimit باید بزرگ‌تر از صفر و کوچک‌تر یا مساوی سقف اصلی باشد.");
        }
    }
}

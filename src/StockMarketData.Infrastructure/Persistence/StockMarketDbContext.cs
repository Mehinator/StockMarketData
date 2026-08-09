using Microsoft.EntityFrameworkCore;
using StockMarketData.Domain.Entities.Ingestion;
using StockMarketData.Domain.Entities.Market;

namespace StockMarketData.Infrastructure.Persistence;

public sealed class StockMarketDbContext(DbContextOptions<StockMarketDbContext> options)
    : DbContext(options)
{
    public DbSet<SyncRun> SyncRuns => Set<SyncRun>();
    public DbSet<ApiResponse> ApiResponses => Set<ApiResponse>();
    public DbSet<ApiDailyUsage> ApiDailyUsages => Set<ApiDailyUsage>();
    public DbSet<SymbolSnapshot> SymbolSnapshots => Set<SymbolSnapshot>();
    public DbSet<SymbolHistory> SymbolHistories => Set<SymbolHistory>();
    public DbSet<IndicatorSnapshot> IndicatorSnapshots => Set<IndicatorSnapshot>();
    public DbSet<SymbolHistoryQueue> SymbolHistoryQueues => Set<SymbolHistoryQueue>();
    public DbSet<MarketDayQueue> MarketDayQueues => Set<MarketDayQueue>();
    public DbSet<DailySymbolMarketData> DailySymbolMarketData => Set<DailySymbolMarketData>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(StockMarketDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}

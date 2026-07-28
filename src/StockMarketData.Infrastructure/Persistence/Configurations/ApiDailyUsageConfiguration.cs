using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class ApiDailyUsageConfiguration : IEntityTypeConfiguration<ApiDailyUsage>
{
    public void Configure(EntityTypeBuilder<ApiDailyUsage> builder)
    {
        builder.ToTable("t_ApiDailyUsage", DbSchemas.Ingestion, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_t_ApiDailyUsage_Counts",
                "[MaximumRequestCount] > 0 AND [InternalRequestLimit] > 0 " +
                "AND [InternalRequestLimit] <= [MaximumRequestCount] " +
                "AND [ReservedRequestCount] >= 0 AND [UsedRequestCount] >= 0 " +
                "AND [FailedRequestCount] >= 0");
        });

        builder.HasKey(x => x.ApiDailyUsageId);
        builder.Property(x => x.ApiDailyUsageId).UseIdentityColumn();
        builder.Property(x => x.RowVersion).IsRowVersion();
        builder.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.UpdatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.HasIndex(x => x.UsageDate).IsUnique();
    }
}

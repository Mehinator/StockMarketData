using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class MarketDayQueueConfiguration : IEntityTypeConfiguration<MarketDayQueue>
{
    public void Configure(EntityTypeBuilder<MarketDayQueue> builder)
    {
        builder.ToTable("t_MarketDayQueue", DbSchemas.Ingestion, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_t_MarketDayQueue_QueueStatus",
                "[QueueStatus] IN (0,1,2,3,4,5)");
            tableBuilder.HasCheckConstraint(
                "CK_t_MarketDayQueue_AttemptCount",
                "[AttemptCount] >= 0");
            tableBuilder.HasCheckConstraint(
                "CK_t_MarketDayQueue_RowCounts",
                "[ReceivedRowCount] >= 0 AND [InsertedRowCount] >= 0 " +
                "AND [UpdatedRowCount] >= 0 AND [SkippedRowCount] >= 0");
        });

        builder.HasKey(x => x.MarketDayQueueId);
        builder.Property(x => x.MarketDayQueueId).UseIdentityColumn();
        builder.Property(x => x.MarketDate).HasColumnType("date");
        builder.Property(x => x.MarketDateFa).HasMaxLength(10).IsRequired();
        builder.Property(x => x.QueueStatus).HasConversion<byte>();
        builder.Property(x => x.AttemptCount).HasDefaultValue((short)0);
        builder.Property(x => x.ReceivedRowCount).HasDefaultValue(0);
        builder.Property(x => x.InsertedRowCount).HasDefaultValue(0);
        builder.Property(x => x.UpdatedRowCount).HasDefaultValue(0);
        builder.Property(x => x.SkippedRowCount).HasDefaultValue(0);
        builder.Property(x => x.LastError).HasMaxLength(2000);
        builder.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.UpdatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.MarketDate)
            .IsUnique()
            .HasDatabaseName("UQ_t_MarketDayQueue_MarketDate");
        builder.HasIndex(x => x.MarketDateFa)
            .IsUnique()
            .HasDatabaseName("UQ_t_MarketDayQueue_MarketDateFa");
        builder.HasIndex(x => new
            {
                x.QueueStatus,
                x.NextAttemptAtUtc,
                x.MarketDate,
                x.MarketDayQueueId
            })
            .HasDatabaseName("IX_t_MarketDayQueue_ReadyToProcess");
        builder.HasIndex(x => new { x.CompletedAtUtc, x.MarketDate })
            .HasDatabaseName("IX_t_MarketDayQueue_CompletedAtUtc");

        builder.HasOne(x => x.LastApiResponse)
            .WithMany()
            .HasForeignKey(x => x.LastApiResponseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

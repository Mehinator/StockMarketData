using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class SymbolHistoryQueueConfiguration : IEntityTypeConfiguration<SymbolHistoryQueue>
{
    public void Configure(EntityTypeBuilder<SymbolHistoryQueue> builder)
    {
        builder.ToTable("t_SymbolHistoryQueue", DbSchemas.Ingestion);

        builder.HasKey(x => x.SymbolHistoryQueueId);
        builder.Property(x => x.SymbolHistoryQueueId).UseIdentityColumn();
        builder.Property(x => x.SymbolName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.QueueStatus).HasConversion<byte>();
        builder.Property(x => x.HistoryDays).HasDefaultValue((short)250);
        builder.Property(x => x.LastError).HasMaxLength(2000);
        builder.Property(x => x.FullName).HasMaxLength(300);
        builder.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.UpdatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(x => x.RowVersion).IsRowVersion();

        builder.HasIndex(x => x.SymbolName)
            .IsUnique()
            .HasDatabaseName("UQ_SymbolHistoryQueue_SymbolName");

        builder.HasIndex(x => x.InstanceCode)
            .IsUnique()
            .HasFilter("[InstanceCode] IS NOT NULL")
            .HasDatabaseName("UX_SymbolHistoryQueue_InstanceCode");

        builder.HasIndex(x => new
            {
                x.QueueStatus,
                x.Priority,
                x.NextAttemptAtUtc,
                x.SymbolHistoryQueueId
            })
            .HasDatabaseName("IX_SymbolHistoryQueue_ReadyToProcess");

        builder.HasOne(x => x.LastApiResponse)
            .WithMany()
            .HasForeignKey(x => x.LastApiResponseId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

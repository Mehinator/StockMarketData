using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class SymbolHistoryConfiguration : IEntityTypeConfiguration<SymbolHistory>
{
    public void Configure(EntityTypeBuilder<SymbolHistory> builder)
    {
        builder.ToTable("t_SymbolHistory", DbSchemas.Ingestion, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_t_SymbolHistory_RecordJson_IsJson",
                "ISJSON([RecordJson]) = 1");
        });

        builder.HasKey(x => x.SymbolHistoryId);
        builder.Property(x => x.SymbolHistoryId).UseIdentityColumn();
        builder.Property(x => x.InstrumentCode).HasMaxLength(100);
        builder.Property(x => x.SymbolName).HasMaxLength(200).IsRequired();
        builder.Property(x => x.TradeDateFa).HasMaxLength(20);
        builder.Property(x => x.RecordJson).HasColumnType("nvarchar(max)");
        builder.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.SyncRun).WithMany().HasForeignKey(x => x.SyncRunId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.ApiResponse).WithMany().HasForeignKey(x => x.ApiResponseId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.ApiResponseId, x.SourceRowNumber }).IsUnique();
        builder.HasIndex(x => new { x.InstrumentCode, x.TradeDateFa })
            .IsUnique()
            .HasDatabaseName("UX_t_SymbolHistory_InstrumentCode_TradeDateFa")
            .HasFilter("[InstrumentCode] IS NOT NULL AND [TradeDateFa] IS NOT NULL");
        builder.HasIndex(x => new { x.InstrumentCode, x.TradeDate });
        builder.HasIndex(x => new { x.SymbolName, x.TradeDate });
    }
}

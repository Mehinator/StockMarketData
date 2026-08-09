using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Market;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class DailySymbolMarketDataConfiguration : IEntityTypeConfiguration<DailySymbolMarketData>
{
    public void Configure(EntityTypeBuilder<DailySymbolMarketData> builder)
    {
        builder.ToTable("t_DailySymbolMarketData", DbSchemas.Market, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_t_DailySymbolMarketData_SourceRowNumber",
                "[SourceRowNumber] > 0");
            tableBuilder.HasCheckConstraint(
                "CK_t_DailySymbolMarketData_RecordJson_IsJson",
                "ISJSON([RecordJson]) = 1");
        });

        builder.HasKey(x => x.DailySymbolMarketDataId);
        builder.Property(x => x.DailySymbolMarketDataId).UseIdentityColumn();
        builder.Property(x => x.MarketDate).HasColumnType("date");
        builder.Property(x => x.MarketDateFa).HasMaxLength(10).IsRequired();
        builder.Property(x => x.SymbolName).HasMaxLength(100).IsRequired();
        builder.Property(x => x.NamadCode).HasMaxLength(32);
        builder.Property(x => x.CompanyCode).HasMaxLength(32);
        builder.Property(x => x.IndustryCode).HasMaxLength(16);
        builder.Property(x => x.SubIndustryCode).HasMaxLength(16);
        builder.Property(x => x.FullName).HasMaxLength(300);
        builder.Property(x => x.LatinName).HasMaxLength(300);
        builder.Property(x => x.TypeName).HasMaxLength(200);
        builder.Property(x => x.SubTypeName).HasMaxLength(200);
        builder.Property(x => x.MarketName).HasMaxLength(200);
        builder.Property(x => x.StateName).HasMaxLength(50);
        builder.Property(x => x.ClosePriceChangePercent).HasColumnType("decimal(19,6)");
        builder.Property(x => x.FinalPriceChangePercent).HasColumnType("decimal(19,6)");
        builder.Property(x => x.PeRatio).HasColumnType("decimal(19,6)");
        builder.Property(x => x.FreeFloatPercent).HasColumnType("decimal(19,6)");
        builder.Property(x => x.RecordJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.ApiResponse)
            .WithMany()
            .HasForeignKey(x => x.ApiResponseId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.MarketDate, x.InstrumentCode })
            .IsUnique()
            .HasDatabaseName("UX_t_DailySymbolMarketData_MarketDate_InstrumentCode");
        builder.HasIndex(x => new { x.ApiResponseId, x.SourceRowNumber })
            .IsUnique()
            .HasDatabaseName("UX_t_DailySymbolMarketData_ApiResponseId_SourceRowNumber");
        builder.HasIndex(x => new { x.InstrumentCode, x.MarketDate })
            .HasDatabaseName("IX_t_DailySymbolMarketData_InstrumentCode_MarketDate");
        builder.HasIndex(x => new { x.MarketDate, x.SymbolName })
            .HasDatabaseName("IX_t_DailySymbolMarketData_MarketDate_SymbolName");
    }
}

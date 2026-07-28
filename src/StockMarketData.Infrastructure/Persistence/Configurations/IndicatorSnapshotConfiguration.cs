using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class IndicatorSnapshotConfiguration : IEntityTypeConfiguration<IndicatorSnapshot>
{
    public void Configure(EntityTypeBuilder<IndicatorSnapshot> builder)
    {
        builder.ToTable("t_IndicatorSnapshot", DbSchemas.Ingestion, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_t_IndicatorSnapshot_ResponseJson_IsJson",
                "ISJSON([ResponseJson]) = 1");
        });

        builder.HasKey(x => x.IndicatorSnapshotId);
        builder.Property(x => x.IndicatorSnapshotId).UseIdentityColumn();
        builder.Property(x => x.IndicatorDate).HasColumnType("date");
        builder.Property(x => x.IndicatorDateFa).HasMaxLength(10).IsRequired();
        builder.Property(x => x.ResponseJson).HasColumnType("nvarchar(max)").IsRequired();

        builder.HasIndex(x => x.IndicatorDate).IsUnique();
    }
}

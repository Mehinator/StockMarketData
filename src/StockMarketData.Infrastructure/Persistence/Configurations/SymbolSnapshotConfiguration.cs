using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class SymbolSnapshotConfiguration : IEntityTypeConfiguration<SymbolSnapshot>
{
    public void Configure(EntityTypeBuilder<SymbolSnapshot> builder)
    {
        builder.ToTable("t_SymbolSnapshot", DbSchemas.Ingestion, tableBuilder =>
        {
            tableBuilder.HasCheckConstraint(
                "CK_t_SymbolSnapshot_ResponseJson_IsJson",
                "ISJSON([ResponseJson]) = 1");
        });

        builder.HasKey(x => x.SymbolSnapshotId);
        builder.Property(x => x.SymbolSnapshotId).UseIdentityColumn();
        builder.Property(x => x.SnapshotDate).HasColumnType("date");
        builder.Property(x => x.SnapshotDateFa).HasMaxLength(10).IsRequired();
        builder.Property(x => x.ResponseJson).HasColumnType("nvarchar(max)").IsRequired();

        builder.HasIndex(x => x.SnapshotDate).IsUnique();
    }
}

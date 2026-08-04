using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using StockMarketData.Domain.Entities.Ingestion;

namespace StockMarketData.Infrastructure.Persistence.Configurations;

public sealed class ApiResponseConfiguration : IEntityTypeConfiguration<ApiResponse>
{
    public void Configure(EntityTypeBuilder<ApiResponse> builder)
    {
        builder.ToTable("t_ApiResponse", DbSchemas.Ingestion);

        builder.HasKey(x => x.ApiResponseId);
        builder.Property(x => x.ApiResponseId).UseIdentityColumn();
        builder.Property(x => x.ApiType).HasConversion<byte>();
        builder.Property(x => x.RequestKey).HasMaxLength(300);
        builder.Property(x => x.RequestParameters).HasMaxLength(1000);
        builder.Property(x => x.ResponseHash).HasMaxLength(64).IsUnicode(false);
        builder.Property(x => x.ResponseBody).HasColumnType("nvarchar(max)");
        builder.Property(x => x.ParseError).HasMaxLength(4000);
        builder.Property(x => x.CreatedAtUtc).HasDefaultValueSql("SYSUTCDATETIME()");

        builder.HasOne(x => x.SyncRun)
            .WithMany()
            .HasForeignKey(x => x.SyncRunId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => new { x.ApiType, x.IsParsed, x.ApiResponseId })
            .HasDatabaseName("IX_t_ApiResponse_ApiType_IsParsed_ApiResponseId");
        builder.HasIndex(x => new { x.ApiType, x.ResponseReceivedAtUtc });
        builder.HasIndex(x => x.ResponseHash);
    }
}

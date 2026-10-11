using ERP.Platform.Organisations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Platform.Persistence.Configurations;

public class AiReportHistoryConfiguration : IEntityTypeConfiguration<AiReportHistory>
{
    public void Configure(EntityTypeBuilder<AiReportHistory> builder)
    {
        builder.ToTable("AiReportHistory");
        builder.HasKey(h => h.Id);
        builder.Property(h => h.ModuleId).HasMaxLength(50).IsRequired();
        builder.Property(h => h.TemplateLabel).HasMaxLength(200);
        builder.Property(h => h.Prompt).HasMaxLength(2000).IsRequired();
        builder.Property(h => h.ReportJson).HasColumnType("nvarchar(max)").IsRequired();
        builder.HasIndex(h => new { h.OrganisationId, h.GeneratedAt });
    }
}

using ERP.Modules.Crm.Domain.Pipeline;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class StageExitCriteriaConfiguration : IEntityTypeConfiguration<StageExitCriteria>
{
    public void Configure(EntityTypeBuilder<StageExitCriteria> builder)
    {
        builder.ToTable("StageExitCriteria");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Stage).HasMaxLength(50).IsRequired();
        builder.Property(s => s.ItemText).HasMaxLength(500).IsRequired();
        builder.HasIndex(s => new { s.TenantId, s.Stage });
    }
}

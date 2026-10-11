using ERP.Modules.Crm.Domain.SalesGoals;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class SalesGoalConfiguration : IEntityTypeConfiguration<SalesGoal>
{
    public void Configure(EntityTypeBuilder<SalesGoal> builder)
    {
        builder.ToTable("SalesGoals");
        builder.HasKey(g => g.Id);
        builder.Property(g => g.Period).HasConversion<string>().HasMaxLength(16);
        builder.Property(g => g.PeriodKey).HasMaxLength(16).IsRequired();
        builder.Property(g => g.TargetAmount).HasPrecision(18, 2);

        builder.HasIndex(g => g.TenantId);
        builder.HasIndex(g => new { g.TenantId, g.PeriodKey });
    }
}

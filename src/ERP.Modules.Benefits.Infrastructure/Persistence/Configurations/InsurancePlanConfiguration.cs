using ERP.Modules.Benefits.Domain.InsurancePlans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Configurations;

public class InsurancePlanConfiguration : IEntityTypeConfiguration<InsurancePlan>
{
    public void Configure(EntityTypeBuilder<InsurancePlan> builder)
    {
        builder.ToTable("InsurancePlans");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Provider).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Type).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.CoverageAmount).HasPrecision(18, 2);
        builder.Property(p => p.MonthlyPremium).HasPrecision(18, 2);

        builder.HasIndex(p => new { p.TenantId, p.Name }).IsUnique();
    }
}

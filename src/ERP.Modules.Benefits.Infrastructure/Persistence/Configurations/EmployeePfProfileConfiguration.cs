using ERP.Modules.Benefits.Domain.PfProfiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Configurations;

public class EmployeePfProfileConfiguration : IEntityTypeConfiguration<EmployeePfProfile>
{
    public void Configure(EntityTypeBuilder<EmployeePfProfile> builder)
    {
        builder.ToTable("EmployeePfProfiles");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Uan).HasMaxLength(12).IsRequired();
        builder.Property(p => p.VoluntaryPfPercentage).HasPrecision(5, 2);

        // Filtered, not a plain unique index: an employee can opt out and later
        // re-enrol, which is a new row (see EmployeePfProfile.Enrol/OptOut) — this
        // only guarantees at most one *currently active* enrollment (EffectiveTo
        // still null) per employee, while historical closed-out rows coexist.
        builder.HasIndex(p => new { p.TenantId, p.EmployeeId })
            .IsUnique()
            .HasFilter("[EffectiveTo] IS NULL");
    }
}

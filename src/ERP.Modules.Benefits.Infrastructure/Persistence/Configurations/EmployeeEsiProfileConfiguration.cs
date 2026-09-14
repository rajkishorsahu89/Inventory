using ERP.Modules.Benefits.Domain.EsiProfiles;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Configurations;

public class EmployeeEsiProfileConfiguration : IEntityTypeConfiguration<EmployeeEsiProfile>
{
    public void Configure(EntityTypeBuilder<EmployeeEsiProfile> builder)
    {
        builder.ToTable("EmployeeEsiProfiles");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.EsiNumber).HasMaxLength(17).IsRequired();

        // Filtered, not a plain unique index: an employee can opt out and later
        // re-enrol, which is a new row (see EmployeeEsiProfile.Enrol/OptOut) — this
        // only guarantees at most one *currently active* enrollment (EffectiveTo
        // still null) per employee, while historical closed-out rows coexist.
        builder.HasIndex(p => new { p.TenantId, p.EmployeeId })
            .IsUnique()
            .HasFilter("[EffectiveTo] IS NULL");
    }
}

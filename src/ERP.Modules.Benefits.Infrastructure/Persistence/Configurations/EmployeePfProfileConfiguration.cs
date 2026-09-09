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

        builder.HasIndex(p => new { p.TenantId, p.EmployeeId }).IsUnique();
    }
}

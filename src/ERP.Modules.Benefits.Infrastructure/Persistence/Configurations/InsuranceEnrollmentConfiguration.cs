using ERP.Modules.Benefits.Domain.InsuranceEnrollments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Benefits.Infrastructure.Persistence.Configurations;

public class InsuranceEnrollmentConfiguration : IEntityTypeConfiguration<InsuranceEnrollment>
{
    public void Configure(EntityTypeBuilder<InsuranceEnrollment> builder)
    {
        builder.ToTable("InsuranceEnrollments");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(e => new { e.TenantId, e.EmployeeId });
        builder.HasIndex(e => e.PlanId);
    }
}

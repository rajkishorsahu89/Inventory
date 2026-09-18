using ERP.Modules.HR.Domain.Offboarding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class OffboardingTaskConfiguration : IEntityTypeConfiguration<OffboardingTask>
{
    public void Configure(EntityTypeBuilder<OffboardingTask> builder)
    {
        builder.ToTable("OffboardingTask");
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Title).HasMaxLength(200).IsRequired();
        builder.Property(t => t.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(t => t.Status).HasConversion<string>().HasMaxLength(20);

        builder.HasIndex(t => t.EmployeeId);
    }
}

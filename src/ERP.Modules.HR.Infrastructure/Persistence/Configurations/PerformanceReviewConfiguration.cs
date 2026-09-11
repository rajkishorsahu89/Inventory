using ERP.Modules.HR.Domain.Performance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class PerformanceReviewConfiguration : IEntityTypeConfiguration<PerformanceReview>
{
    public void Configure(EntityTypeBuilder<PerformanceReview> builder)
    {
        builder.ToTable("PerformanceReview");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ManagerComments).HasMaxLength(4000);
        builder.Property(r => r.EmployeeComments).HasMaxLength(4000);

        builder.HasIndex(r => r.EmployeeId);
        builder.HasIndex(r => r.ReviewerId);
    }
}

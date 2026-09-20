using ERP.Modules.HR.Domain.Offboarding;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class ExitInterviewConfiguration : IEntityTypeConfiguration<ExitInterview>
{
    public void Configure(EntityTypeBuilder<ExitInterview> builder)
    {
        builder.ToTable("ExitInterview");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.Reason).HasConversion<string>().HasMaxLength(30);
        builder.Property(i => i.Sentiment).HasConversion<string>().HasMaxLength(20);
        builder.Property(i => i.Feedback).HasMaxLength(4000).IsRequired();

        builder.HasIndex(i => i.EmployeeId).IsUnique();
    }
}

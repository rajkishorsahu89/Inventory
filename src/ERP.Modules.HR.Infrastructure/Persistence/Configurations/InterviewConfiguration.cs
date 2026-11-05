using ERP.Modules.HR.Domain.Recruitment;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class InterviewConfiguration : IEntityTypeConfiguration<Interview>
{
    public void Configure(EntityTypeBuilder<Interview> builder)
    {
        builder.ToTable("Interview");
        builder.HasKey(i => i.Id);
        builder.Property(i => i.RoundLabel).HasMaxLength(100);
        builder.Property(i => i.Notes).HasMaxLength(2000);
        builder.Property(i => i.Feedback).HasMaxLength(2000);
        builder.Property(i => i.CandidateStatus).IsRequired().HasMaxLength(20).HasDefaultValue("Pending");

        builder.HasIndex(i => i.JobApplicationId);
    }
}

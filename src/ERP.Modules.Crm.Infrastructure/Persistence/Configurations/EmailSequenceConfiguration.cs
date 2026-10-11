using ERP.Modules.Crm.Domain.EmailSequences;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Crm.Infrastructure.Persistence.Configurations;

public class EmailSequenceConfiguration : IEntityTypeConfiguration<EmailSequence>
{
    public void Configure(EntityTypeBuilder<EmailSequence> builder)
    {
        builder.ToTable("EmailSequences");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Name).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Description).HasMaxLength(1000);
        builder.HasMany(s => s.Steps).WithOne().HasForeignKey(st => st.SequenceId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(s => s.TenantId);
    }
}

public class EmailSequenceStepConfiguration : IEntityTypeConfiguration<EmailSequenceStep>
{
    public void Configure(EntityTypeBuilder<EmailSequenceStep> builder)
    {
        builder.ToTable("EmailSequenceSteps");
        builder.HasKey(st => st.Id);
        builder.Property(st => st.Subject).HasMaxLength(500).IsRequired();
        builder.Property(st => st.Body).HasMaxLength(10000).IsRequired();
        builder.HasIndex(st => st.SequenceId);
    }
}

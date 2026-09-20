using ERP.Modules.HR.Domain.EmployeeCases;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class EmployeeCaseConfiguration : IEntityTypeConfiguration<EmployeeCase>
{
    public void Configure(EntityTypeBuilder<EmployeeCase> builder)
    {
        builder.ToTable("EmployeeCase");
        builder.HasKey(c => c.Id);
        builder.Property(c => c.Type).HasConversion<string>().HasMaxLength(30);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Description).HasMaxLength(4000).IsRequired();
        builder.Property(c => c.RelatedParty).HasMaxLength(200);
        builder.Property(c => c.ResolutionNotes).HasMaxLength(4000);

        builder.HasIndex(c => c.EmployeeId);
    }
}

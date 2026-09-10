using ERP.Modules.HR.Domain.PriorEmployments;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class PriorEmploymentConfiguration : IEntityTypeConfiguration<PriorEmployment>
{
    public void Configure(EntityTypeBuilder<PriorEmployment> builder)
    {
        builder.ToTable("PriorEmployment");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(p => p.JobTitle).HasMaxLength(200).IsRequired();

        builder.HasIndex(p => p.EmployeeId);
    }
}

using ERP.Modules.HR.Domain.EmployeeNominations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class EmployeeNominationConfiguration : IEntityTypeConfiguration<EmployeeNomination>
{
    public void Configure(EntityTypeBuilder<EmployeeNomination> builder)
    {
        builder.ToTable("EmployeeNomination");
        builder.HasKey(n => n.Id);
        builder.Property(n => n.Name).HasMaxLength(200).IsRequired();
        builder.Property(n => n.Relationship).HasMaxLength(50).IsRequired();
        builder.Property(n => n.NominationType).HasMaxLength(20).IsRequired();
        builder.Property(n => n.SharePercentage).HasColumnType("decimal(5,2)");

        builder.HasIndex(n => n.EmployeeId);
    }
}

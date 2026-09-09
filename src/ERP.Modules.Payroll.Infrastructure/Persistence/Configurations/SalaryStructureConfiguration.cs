using ERP.Modules.Payroll.Domain.SalaryStructures;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class SalaryStructureConfiguration : IEntityTypeConfiguration<SalaryStructure>
{
    public void Configure(EntityTypeBuilder<SalaryStructure> builder)
    {
        builder.ToTable("SalaryStructures");
        builder.HasKey(s => s.Id);
        builder.Property(s => s.Basic).HasPrecision(12, 2);
        builder.Property(s => s.Hra).HasPrecision(12, 2);
        builder.Property(s => s.SpecialAllowance).HasPrecision(12, 2);
        builder.Ignore(s => s.Gross); // computed property, not a column

        builder.HasIndex(s => new { s.TenantId, s.EmployeeId }).IsUnique();
    }
}

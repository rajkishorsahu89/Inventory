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
        builder.Property(s => s.LtaAllowance).HasPrecision(12, 2);
        builder.Property(s => s.MobileAllowance).HasPrecision(12, 2);
        builder.Property(s => s.PetrolAllowance).HasPrecision(12, 2);
        builder.Property(s => s.DriverAllowance).HasPrecision(12, 2);
        builder.Property(s => s.ProfessionalImprovementAllowance).HasPrecision(12, 2);
        builder.Property(s => s.InternetAllowance).HasPrecision(12, 2);
        builder.Property(s => s.MealAllowance).HasPrecision(12, 2);
        builder.Ignore(s => s.Gross); // computed property, not a column

        // Not unique — an employee can have multiple structures over time (a raise
        // is a new effective-dated row, not an edit to the old one). See
        // SalaryStructureRepository/ReadService for how "current" is resolved.
        builder.HasIndex(s => new { s.TenantId, s.EmployeeId });
    }
}

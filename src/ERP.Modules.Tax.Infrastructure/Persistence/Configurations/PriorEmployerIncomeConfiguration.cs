using ERP.Modules.Tax.Domain.PriorEmployerIncomes;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Tax.Infrastructure.Persistence.Configurations;

public class PriorEmployerIncomeConfiguration : IEntityTypeConfiguration<PriorEmployerIncome>
{
    public void Configure(EntityTypeBuilder<PriorEmployerIncome> builder)
    {
        builder.ToTable("PriorEmployerIncomes");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(e => e.EmployerName).HasMaxLength(200);
        builder.Property(e => e.IncomeEarned).HasPrecision(12, 2);
        builder.Property(e => e.TaxDeducted).HasPrecision(12, 2);
        builder.Property(e => e.RejectionReason).HasMaxLength(500);

        // Not unique — a mid-year joiner can genuinely have had more than one prior
        // employer in the same financial year, unlike EmployeeTaxDeclaration.
        builder.HasIndex(e => new { e.TenantId, e.EmployeeId, e.FinancialYearStartYear });
    }
}

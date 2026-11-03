using ERP.Modules.Payroll.Domain.PayrollRuns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class PayrollItemConfiguration : IEntityTypeConfiguration<PayrollItem>
{
    public void Configure(EntityTypeBuilder<PayrollItem> builder)
    {
        builder.ToTable("PayrollItems");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Basic).HasPrecision(12, 2);
        builder.Property(i => i.Hra).HasPrecision(12, 2);
        builder.Property(i => i.SpecialAllowance).HasPrecision(12, 2);
        builder.Property(i => i.LtaAllowance).HasPrecision(12, 2);
        builder.Property(i => i.MobileAllowance).HasPrecision(12, 2);
        builder.Property(i => i.PetrolAllowance).HasPrecision(12, 2);
        builder.Property(i => i.DriverAllowance).HasPrecision(12, 2);
        builder.Property(i => i.ProfessionalImprovementAllowance).HasPrecision(12, 2);
        builder.Property(i => i.InternetAllowance).HasPrecision(12, 2);
        builder.Property(i => i.MealAllowance).HasPrecision(12, 2);
        builder.Property(i => i.GrossPay).HasPrecision(12, 2);
        builder.Property(i => i.PfWage).HasPrecision(12, 2);
        builder.Property(i => i.PfEmployeeContribution).HasPrecision(12, 2);
        builder.Property(i => i.PfEmployerContribution).HasPrecision(12, 2);
        builder.Property(i => i.PensionContribution).HasPrecision(12, 2);
        builder.Property(i => i.EdliContribution).HasPrecision(12, 2);
        builder.Property(i => i.EsiEmployeeDeduction).HasPrecision(12, 2);
        builder.Property(i => i.EsiEmployerContribution).HasPrecision(12, 2);
        builder.Property(i => i.TaxDeducted).HasPrecision(12, 2);
        builder.Property(i => i.ProfessionalTaxDeducted).HasPrecision(12, 2);
        builder.Property(i => i.LoanDeduction).HasPrecision(12, 2);
        builder.Property(i => i.ReimbursementAmount).HasPrecision(12, 2);
        builder.Property(i => i.BonusAmount).HasPrecision(12, 2);
        builder.Property(i => i.GratuityAmount).HasPrecision(12, 2);
        builder.Property(i => i.LeaveEncashmentAmount).HasPrecision(12, 2);
        builder.Property(i => i.LopDeduction).HasPrecision(12, 2);
        builder.Property(i => i.NetPay).HasPrecision(12, 2);

        // Supports GetCompletedItemTotalsByEmployeeIds, which now runs once per
        // employee per payroll run (annualized TDS) — same frequency class as the
        // batched loan/claim/bonus lookups already in RunPayrollCommandHandler.
        builder.HasIndex(i => new { i.EmployeeId, i.PayrollRunId });
    }
}

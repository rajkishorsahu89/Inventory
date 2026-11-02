using ERP.Modules.Payroll.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class LoanConfiguration : IEntityTypeConfiguration<Loan>
{
    public void Configure(EntityTypeBuilder<Loan> builder)
    {
        builder.ToTable("Loans");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Purpose).HasMaxLength(500);
        builder.Property(l => l.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(l => l.PrincipalAmount).HasPrecision(12, 2);
        builder.Property(l => l.MonthlyEmi).HasPrecision(12, 2);
        builder.Property(l => l.OutstandingBalance).HasPrecision(12, 2);
        builder.Property(l => l.InterestRateAnnual).HasPrecision(5, 2);

        // At most one active loan per employee — a second Pending request can
        // still exist, but only one can ever be approved into Active at a time.
        builder.HasIndex(l => new { l.TenantId, l.EmployeeId })
            .IsUnique()
            .HasFilter("[Status] = 'Active'");
    }
}

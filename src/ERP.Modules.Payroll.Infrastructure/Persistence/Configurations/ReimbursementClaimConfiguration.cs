using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class ReimbursementClaimConfiguration : IEntityTypeConfiguration<ReimbursementClaim>
{
    public void Configure(EntityTypeBuilder<ReimbursementClaim> builder)
    {
        builder.ToTable("ReimbursementClaims");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(c => c.Description).HasMaxLength(500);
        builder.Property(c => c.InvoiceNumber).HasMaxLength(100);
        builder.Property(c => c.Amount).HasPrecision(12, 2);

        builder.HasIndex(c => new { c.TenantId, c.EmployeeId, c.Status });
    }
}

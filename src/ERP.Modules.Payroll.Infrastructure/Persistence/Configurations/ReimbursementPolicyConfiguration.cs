using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class ReimbursementPolicyConfiguration : IEntityTypeConfiguration<ReimbursementPolicy>
{
    public void Configure(EntityTypeBuilder<ReimbursementPolicy> builder)
    {
        builder.ToTable("ReimbursementPolicies");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Category).HasConversion<string>().HasMaxLength(20);
        builder.Property(p => p.AutoApproveLimit).HasPrecision(12, 2);
        builder.Property(p => p.ReceiptRequiredAbove).HasPrecision(12, 2);

        builder.HasIndex(p => new { p.TenantId, p.Category }).IsUnique();
    }
}

using ERP.Modules.Payroll.Domain.Reimbursements;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class ReimbursementReceiptConfiguration : IEntityTypeConfiguration<ReimbursementReceipt>
{
    public void Configure(EntityTypeBuilder<ReimbursementReceipt> builder)
    {
        builder.ToTable("ReimbursementReceipts");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.FileName).HasMaxLength(255);
        builder.Property(r => r.ContentType).HasMaxLength(100);
        builder.Property(r => r.StorageKey).HasMaxLength(512);

        builder.HasIndex(r => new { r.TenantId, r.ClaimId });
    }
}

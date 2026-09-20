using ERP.Modules.Payroll.Domain.SalaryRevisions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class SalaryRevisionRequestConfiguration : IEntityTypeConfiguration<SalaryRevisionRequest>
{
    public void Configure(EntityTypeBuilder<SalaryRevisionRequest> builder)
    {
        builder.ToTable("SalaryRevisionRequests");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.CurrentBasic).HasPrecision(12, 2);
        builder.Property(r => r.CurrentHra).HasPrecision(12, 2);
        builder.Property(r => r.CurrentSpecialAllowance).HasPrecision(12, 2);
        builder.Property(r => r.ProposedBasic).HasPrecision(12, 2);
        builder.Property(r => r.ProposedHra).HasPrecision(12, 2);
        builder.Property(r => r.ProposedSpecialAllowance).HasPrecision(12, 2);
        builder.Property(r => r.Reason).HasMaxLength(1000).IsRequired();
        builder.Property(r => r.RejectionReason).HasMaxLength(1000);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Ignore(r => r.CurrentGross);
        builder.Ignore(r => r.ProposedGross);

        builder.HasIndex(r => new { r.TenantId, r.EmployeeId });
        builder.HasIndex(r => new { r.TenantId, r.RequestedByUserId });
        builder.HasIndex(r => new { r.TenantId, r.Status });
    }
}

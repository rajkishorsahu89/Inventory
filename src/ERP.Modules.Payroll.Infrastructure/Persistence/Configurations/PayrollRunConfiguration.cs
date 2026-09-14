using ERP.Modules.Payroll.Domain.PayrollRuns;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class PayrollRunConfiguration : IEntityTypeConfiguration<PayrollRun>
{
    public void Configure(EntityTypeBuilder<PayrollRun> builder)
    {
        builder.ToTable("PayrollRuns");
        builder.HasKey(r => r.Id);
        builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.RunType).HasConversion<string>().HasMaxLength(20);
        builder.Property(r => r.ReversalReason).HasMaxLength(500);
        builder.Property(r => r.Reason).HasMaxLength(500);

        // Filtered so a reversed or discarded run doesn't permanently block re-running
        // that period — both are ways of saying "this row isn't the authoritative
        // payroll for this period anymore," and the redo needs a fresh row. Off-cycle
        // runs are excluded from the uniqueness check entirely — only Regular runs
        // compete for "the one run for this period."
        builder.HasIndex(r => new { r.TenantId, r.PayPeriodYear, r.PayPeriodMonth })
            .IsUnique()
            .HasFilter("[Status] <> 'Reversed' AND [Status] <> 'Discarded' AND [RunType] = 'Regular'");

        builder.Metadata.FindNavigation(nameof(PayrollRun.Items))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.Items)
            .WithOne()
            .HasForeignKey(i => i.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

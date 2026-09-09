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

        builder.HasIndex(r => new { r.TenantId, r.PayPeriodYear, r.PayPeriodMonth }).IsUnique();

        builder.Metadata.FindNavigation(nameof(PayrollRun.Items))!
            .SetPropertyAccessMode(PropertyAccessMode.Field);

        builder.HasMany(r => r.Items)
            .WithOne()
            .HasForeignKey(i => i.PayrollRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

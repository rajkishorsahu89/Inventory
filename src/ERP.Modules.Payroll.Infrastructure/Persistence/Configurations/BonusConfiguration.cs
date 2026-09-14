using ERP.Modules.Payroll.Domain.Bonuses;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class BonusConfiguration : IEntityTypeConfiguration<Bonus>
{
    public void Configure(EntityTypeBuilder<Bonus> builder)
    {
        builder.ToTable("Bonuses");
        builder.HasKey(b => b.Id);

        builder.Property(b => b.Status).HasConversion<string>().HasMaxLength(20);
        builder.Property(b => b.Reason).HasMaxLength(500);
        builder.Property(b => b.Amount).HasPrecision(12, 2);

        builder.HasIndex(b => new { b.TenantId, b.EmployeeId, b.Status });
    }
}

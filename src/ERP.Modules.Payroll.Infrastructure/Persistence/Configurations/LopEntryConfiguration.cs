using ERP.Modules.Payroll.Domain.Lop;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.Payroll.Infrastructure.Persistence.Configurations;

public class LopEntryConfiguration : IEntityTypeConfiguration<LopEntry>
{
    public void Configure(EntityTypeBuilder<LopEntry> builder)
    {
        builder.ToTable("LopEntries");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.Reason).HasMaxLength(500);
        builder.Property(l => l.LopDays).HasPrecision(5, 2);

        builder.HasIndex(l => new { l.TenantId, l.EmployeeId, l.Year, l.Month });
    }
}

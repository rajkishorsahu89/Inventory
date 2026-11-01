using ERP.Modules.HR.Domain.ShiftRota;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class ShiftRotaEntryConfiguration : IEntityTypeConfiguration<ShiftRotaEntry>
{
    public void Configure(EntityTypeBuilder<ShiftRotaEntry> builder)
    {
        builder.ToTable("ShiftRotaEntries");
        builder.HasKey(e => e.Id);
        builder.Property(e => e.EmployeeId).IsRequired();
        builder.Property(e => e.ShiftId).IsRequired();
        builder.Property(e => e.Date).IsRequired();

        builder.HasIndex(e => new { e.TenantId, e.EmployeeId, e.Date }).IsUnique();
        builder.HasIndex(e => new { e.TenantId, e.Date });
    }
}

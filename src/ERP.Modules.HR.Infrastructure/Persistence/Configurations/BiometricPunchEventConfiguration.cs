using ERP.Modules.HR.Domain.BiometricDevices;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ERP.Modules.HR.Infrastructure.Persistence.Configurations;

public class BiometricPunchEventConfiguration : IEntityTypeConfiguration<BiometricPunchEvent>
{
    public void Configure(EntityTypeBuilder<BiometricPunchEvent> builder)
    {
        builder.ToTable("BiometricPunchEvents", schema: "attendance");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.DeviceUserId).HasMaxLength(100).IsRequired();
        builder.Property(p => p.DeviceEventId).HasMaxLength(100);

        builder.HasIndex(p => new { p.TenantId, p.DeviceId, p.ReceivedAt });

        // Filtered, not plain unique: DeviceEventId is optional (most devices don't
        // send one) so every existing/untagged row must be allowed to coexist.
        builder.HasIndex(p => new { p.TenantId, p.DeviceId, p.DeviceEventId })
            .IsUnique()
            .HasFilter("[DeviceEventId] IS NOT NULL");
    }
}

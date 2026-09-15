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

        builder.HasIndex(p => new { p.TenantId, p.DeviceId, p.ReceivedAt });
    }
}
